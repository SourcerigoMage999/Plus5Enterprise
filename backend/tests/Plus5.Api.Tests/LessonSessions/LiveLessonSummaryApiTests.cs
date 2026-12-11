using System.Net;
using System.Security.Claims;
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

public sealed class LiveLessonSummaryApiTests
{
    [Fact]
    public async Task LiveLessonSummaryRequiresTeacherAndAppliesReadScopeAndNoStore()
    {
        var query = new CapturingSummaryQuery();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(LiveLessonSummaryApiTests).Assembly.FullName,
            EnvironmentName = Environments.Development,
        });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddProblemDetails();
        builder.Services.AddTeacherIdentity(isDevelopment: true, "http://frontend.test");
        builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServiceExtensions.CookieScheme,
            options => options.Events.OnValidatePrincipal = _ => Task.CompletedTask);
        builder.Services.AddSingleton<ILiveLessonSummaryQuery>(query);
        builder.Services.AddSingleton<IStudentDiagnosticQuery>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<ILessonSessionService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IActivityRuntimeService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/test/sign-in/{id:guid}/{kind}", async (Guid id, string kind, HttpContext context) =>
        {
            await context.SignInAsync(IdentityServiceExtensions.CookieScheme, new ClaimsPrincipal(new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, id.ToString("D")), new(ClaimTypes.Email, "teacher@plus5.local"),
                    new(IdentityClaims.SessionId, Guid.NewGuid().ToString("D")), new(IdentityClaims.AccountType, kind)], "Test")));
            return TypedResults.NoContent();
        }).AllowAnonymous();
        app.MapLessonSessions();
        await app.StartAsync();
        using var client = app.GetTestClient();
        var teacher = Guid.NewGuid();
        var session = Guid.NewGuid();
        var activity = Guid.NewGuid();
        var participant = Guid.NewGuid();
        var path = $"/api/v1/lesson-sessions/{session:D}/live-summary";
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        async Task SignInAsync(string kind)
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            using var response = await client.GetAsync($"/test/sign-in/{teacher:D}/{kind}");
            client.DefaultRequestHeaders.Add("Cookie", Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';', 2)[0]);
        }

        await SignInAsync("Student");
        using var forbidden = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Null(query.Scope);

        await SignInAsync(IdentityClaims.TeacherAccountType);
        using var invalid = await client.GetAsync(path + "?historyPage=2");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var missing = await client.GetAsync(path + $"?activityId={activity:D}&participantId={participant:D}&historyPage=2");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(missing.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.TeacherId);
        Assert.Equal(session, query.SessionId);
        Assert.Equal(new(activity, participant, HistoryPage: 2), query.Scope);
    }

    private sealed class CapturingSummaryQuery : ILiveLessonSummaryQuery
    {
        public Guid TeacherId { get; private set; }
        public Guid SessionId { get; private set; }
        public LiveLessonSummaryScope? Scope { get; private set; }

        public Task<LiveLessonSummaryResult> ReadAsync(Guid teacherId, Guid sessionId, LiveLessonSummaryScope scope,
            CancellationToken cancellationToken)
        {
            TeacherId = teacherId;
            SessionId = sessionId;
            Scope = scope;
            return Task.FromResult(new LiveLessonSummaryResult(scope.IsValid()
                ? LiveLessonSummaryFailure.NotFound : LiveLessonSummaryFailure.InvalidPage));
        }
    }
}
