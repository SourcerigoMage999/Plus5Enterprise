using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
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

public sealed class StudentDiagnosticApiTests
{
    [Fact]
    public async Task DiagnosticRequiresTeacherAndBindsProtectedCursorToReadScope()
    {
        var query = new CapturingQuery();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(StudentDiagnosticApiTests).Assembly.FullName,
            EnvironmentName = Environments.Development,
        });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddProblemDetails();
        builder.Services.AddTeacherIdentity(isDevelopment: true, "http://frontend.test");
        builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServiceExtensions.CookieScheme,
            options => options.Events.OnValidatePrincipal = _ => Task.CompletedTask);
        builder.Services.AddSingleton<IStudentDiagnosticQuery>(query);
        builder.Services.AddSingleton<ILessonSessionService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IActivityRuntimeService>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/test/sign-in/{id:guid}/{kind}", async (Guid id, string kind, HttpContext context) =>
        {
            await context.SignInAsync(IdentityServiceExtensions.CookieScheme,
                new ClaimsPrincipal(new ClaimsIdentity(
                    [new(ClaimTypes.NameIdentifier, id.ToString("D")), new(ClaimTypes.Email, "teacher@plus5.local"),
                        new(IdentityClaims.SessionId, Guid.NewGuid().ToString("D")),
                        new(IdentityClaims.AccountType, kind)], "Test")));
            return TypedResults.NoContent();
        }).AllowAnonymous();
        app.MapLessonSessions();
        await app.StartAsync();
        using var client = app.GetTestClient();
        var teacher = Guid.NewGuid();
        var session = Guid.NewGuid();
        var participant = Guid.NewGuid();
        var path = $"/api/v1/lesson-sessions/{session:D}/participants/{participant:D}/diagnostic";
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        async Task SetSessionAsync(string kind)
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            using var signedIn = await client.GetAsync($"/test/sign-in/{teacher:D}/{kind}");
            client.DefaultRequestHeaders.Add("Cookie", Assert.Single(signedIn.Headers.GetValues("Set-Cookie")).Split(';', 2)[0]);
        }

        await SetSessionAsync("Student");
        using var forbidden = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        await SetSessionAsync(IdentityClaims.TeacherAccountType);
        using var invalid = await client.GetAsync(path + "?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var owned = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, owned.StatusCode);
        Assert.True(owned.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.TeacherId);
        var body = await owned.Content.ReadFromJsonAsync<JsonElement>();
        var cursor = body.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrWhiteSpace(cursor));

        using var continuation = await client.GetAsync(path + "?cursor=" + Uri.EscapeDataString(cursor));
        Assert.Equal(HttpStatusCode.OK, continuation.StatusCode);
        Assert.Equal(4, query.Cursor?.Revision);
        using var wrongScope = await client.GetAsync(path + $"?activityId={Guid.NewGuid():D}&cursor=" + Uri.EscapeDataString(cursor));
        Assert.Equal(HttpStatusCode.BadRequest, wrongScope.StatusCode);
        query.Deny = true;
        using var foreign = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.True(foreign.Headers.CacheControl?.NoStore);
    }

    private sealed class CapturingQuery : IStudentDiagnosticQuery
    {
        public Guid TeacherId { get; private set; }
        public StudentDiagnosticCursor? Cursor { get; private set; }
        public bool Deny { get; set; }
        public Task<StudentDiagnosticResult> ReadAsync(Guid teacherId, Guid sessionId, Guid participantId,
            Guid? activityId, int pageSize, StudentDiagnosticCursor? cursor, CancellationToken cancellationToken)
        {
            TeacherId = teacherId;
            Cursor = cursor;
            var now = DateTimeOffset.UtcNow;
            return Task.FromResult(Deny ? new StudentDiagnosticResult(StudentDiagnosticFailure.NotFound)
                : new StudentDiagnosticResult(StudentDiagnosticFailure.None,
                    new(sessionId, "InProgress", 4, now, participantId, "Učenik", activityId, null,
                        null, null, 1, 1, []), new(4, now, Guid.NewGuid())));
        }
    }
}
