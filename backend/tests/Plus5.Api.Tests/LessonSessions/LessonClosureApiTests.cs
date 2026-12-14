using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Plus5.Api.Identity;
using Plus5.Api.LessonSessions;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.Tests.LessonSessions;

public sealed class LessonClosureApiTests
{
    [Fact]
    public async Task LessonClosureRoutesRequireTeacherAndCsrfAndRejectUnexpectedScore()
    {
        var teacher = Guid.NewGuid();
        var fake = new CapturingClosure();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(LessonClosureApiTests).Assembly.FullName,
            EnvironmentName = Environments.Development,
        });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddProblemDetails();
        builder.Services.AddTeacherIdentity(true, "http://frontend.test");
        builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServiceExtensions.CookieScheme,
            options => options.Events.OnValidatePrincipal = _ => Task.CompletedTask);
        builder.Services.AddSingleton<ILessonClosureService>(fake);
        builder.Services.AddSingleton<ILessonSessionService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IActivityRuntimeService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IStudentDiagnosticQuery>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/test/sign-in/{kind}", async (string kind, HttpContext context) =>
        {
            await context.SignInAsync(IdentityServiceExtensions.CookieScheme, new ClaimsPrincipal(new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, teacher.ToString("D")), new(ClaimTypes.Email, "teacher@plus5.local"),
                    new(IdentityClaims.SessionId, Guid.NewGuid().ToString("D")), new(IdentityClaims.AccountType, kind)], "Test")));
            return TypedResults.NoContent();
        }).AllowAnonymous();
        app.MapGet("/test/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            TypedResults.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));
        app.MapLessonSessions();
        await app.StartAsync();
        using var client = app.GetTestClient();
        var path = $"/api/v1/lesson-sessions/{Guid.NewGuid():D}";
        using var anonymous = await client.GetAsync(path + "/closure-preview");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        async Task<string> SignInAsync(string kind)
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            using var signIn = await client.GetAsync("/test/sign-in/" + kind);
            var cookie = Assert.Single(signIn.Headers.GetValues("Set-Cookie")).Split(';', 2)[0];
            client.DefaultRequestHeaders.Add("Cookie", cookie);
            return cookie;
        }

        await SignInAsync("Student");
        using var forbidden = await client.GetAsync(path + "/closure-record");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Null(fake.Teacher);
        var authCookie = await SignInAsync(IdentityClaims.TeacherAccountType);
        using var missing = await client.GetAsync(path + "/closure-preview");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(missing.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, fake.Teacher);

        var request = new CompleteLessonRequest(Guid.NewGuid(), 1, true, "Achieved", true, [], null, null, null, null);
        using var withoutCsrf = await client.PostAsJsonAsync(path + "/complete", request);
        Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);
        Assert.Equal(0, fake.Writes);
        using var csrfResponse = await client.GetAsync("/test/csrf");
        var csrfCookie = Assert.Single(csrfResponse.Headers.GetValues("Set-Cookie")).Split(';', 2)[0];
        var csrfBody = await csrfResponse.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", authCookie + "; " + csrfCookie);
        client.DefaultRequestHeaders.Add(IdentityServiceExtensions.CsrfHeaderName, csrfBody.GetProperty("token").GetString());
        using var arbitraryScore = await client.PostAsJsonAsync(path + "/complete", new
        {
            request.OperationId, request.ExpectedRevision, request.Confirmed, request.GoalOutcome, request.ExcludeUnselected,
            EvidenceChoices = new[] { new { AttemptId = Guid.NewGuid(), Disposition = "IncludeAsEvidence", PerformanceScore = 1 } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, arbitraryScore.StatusCode);
        Assert.Equal(0, fake.Writes);
        using var accepted = await client.PostAsJsonAsync(path + "/complete", request);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.True(accepted.Headers.CacheControl?.NoStore);
        Assert.Equal(1, fake.Writes);
    }

    private sealed class CapturingClosure : ILessonClosureService
    {
        public Guid? Teacher { get; private set; }
        public int Writes { get; private set; }

        public Task<LessonClosureResult<LessonClosurePreview>> PreviewAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token)
        {
            Teacher = teacherId;
            return Task.FromResult(new LessonClosureResult<LessonClosurePreview>(LessonClosureFailure.NotFound));
        }

        public Task<LessonClosureResult<LessonClosureRecord>> RecordAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token) =>
            Task.FromResult(new LessonClosureResult<LessonClosureRecord>(LessonClosureFailure.NotFound));

        public Task<LessonClosureResult<LessonClosureReceipt>> CompleteAsync(Guid teacherId, Guid sessionId, CompleteLessonRequest request, CancellationToken token)
        {
            Writes++;
            return Task.FromResult(new LessonClosureResult<LessonClosureReceipt>(LessonClosureFailure.None,
                new(sessionId, request.OperationId, request.ExpectedRevision + 1, "Completed", DateTimeOffset.UtcNow)));
        }

        public Task<LessonClosureResult<LessonClosureReceipt>> VoidAsync(Guid teacherId, Guid sessionId, VoidLessonRequest request, CancellationToken token) =>
            Task.FromResult(new LessonClosureResult<LessonClosureReceipt>(LessonClosureFailure.NotFound));
    }
}
