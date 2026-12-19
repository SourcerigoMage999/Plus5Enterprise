using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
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

public sealed class LessonHistoryApiTests
{
    [Fact]
    public async Task LessonHistoryRoutesRequireTeacherUsePrincipalAndDoNotCachePrivateData()
    {
        var query = new CapturingHistoryQuery();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddProblemDetails();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddTeacherIdentity(isDevelopment: true, "http://frontend.test");
        builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServiceExtensions.CookieScheme,
            settings => settings.Events.OnValidatePrincipal = _ => Task.CompletedTask);
        builder.Services.AddSingleton<ILessonHistoryQuery>(query);
        builder.Services.AddSingleton<ILessonHistoryDetailQuery>(query);
        builder.Services.AddSingleton<ILessonSessionService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IActivityRuntimeService>(_ => throw new NotSupportedException());
        builder.Services.AddSingleton<IStudentDiagnosticQuery>(_ => throw new NotSupportedException());
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/test/sign-in/{id:guid}/{kind}", async (Guid id, string kind, HttpContext context) =>
        {
            await context.SignInAsync(IdentityServiceExtensions.CookieScheme, new ClaimsPrincipal(new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, id.ToString("D")), new(ClaimTypes.Email, "history@plus5.local"),
                    new(IdentityClaims.SessionId, Guid.NewGuid().ToString("D")), new(IdentityClaims.AccountType, kind)], "Test")));
            return TypedResults.NoContent();
        }).AllowAnonymous();
        app.MapLessonSessions();
        await app.StartAsync();
        using var client = app.GetTestClient();
        var teacher = Guid.NewGuid();
        var student = Guid.NewGuid();
        const string path = "/api/v1/lesson-sessions/history";
        using var anonymous = await client.GetAsync(path);
        using var anonymousOptions = await client.GetAsync(path + "/options?kind=Student");
        var session = Guid.NewGuid();
        var detailPath = $"/api/v1/lesson-sessions/{session:D}/history";
        using var anonymousDetail = await client.GetAsync(detailPath);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousOptions.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousDetail.StatusCode);

        async Task SignInAsync(string kind)
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            using var response = await client.GetAsync($"/test/sign-in/{teacher:D}/{kind}");
            client.DefaultRequestHeaders.Add("Cookie", Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';', 2)[0]);
        }

        await SignInAsync("Student");
        using var forbidden = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var forbiddenDetail = await client.GetAsync(detailPath);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDetail.StatusCode);
        Assert.Null(query.Filter);
        await SignInAsync(IdentityClaims.TeacherAccountType);
        using var rejected = await client.GetAsync(path + $"?studentId={student:D}&from=2026-03-29&pageSize=10&teacherId={Guid.NewGuid():D}");
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
        Assert.True(rejected.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.TeacherId);
        Assert.Equal(new(StudentId: student, From: new DateOnly(2026, 3, 29), PageSize: 10), query.Filter);
        using var options = await client.GetAsync(path + "/options?kind=Student");
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        Assert.True(options.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.TeacherId);
        var activity = Guid.NewGuid();
        using var detail = await client.GetAsync(detailPath + $"?studentId={student:D}&activityId={activity:D}&manifestPage=2");
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.True(detail.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.TeacherId);
        Assert.Equal(session, query.SessionId);
        Assert.Equal(new(StudentId: student), query.Filter);
        Assert.Equal(new(ActivityId: activity, ManifestPage: 2), query.DetailScope);
    }

    private sealed class CapturingHistoryQuery : ILessonHistoryQuery, ILessonHistoryDetailQuery
    {
        public Guid TeacherId { get; private set; }
        public LessonHistoryFilter? Filter { get; private set; }
        public Guid SessionId { get; private set; }
        public LessonHistoryDetailScope? DetailScope { get; private set; }

        public Task<LessonHistoryResult<LessonHistoryPage>> ReadAsync(Guid teacherId, LessonHistoryFilter filter, CancellationToken token)
        {
            TeacherId = teacherId;
            Filter = filter;
            return Task.FromResult(new LessonHistoryResult<LessonHistoryPage>(LessonHistoryFailure.NotFound));
        }

        public Task<LessonHistoryResult<IReadOnlyList<LessonHistoryOption>>> OptionsAsync(Guid teacherId, string kind, string? search,
            Guid? selectedId, CancellationToken token)
        {
            TeacherId = teacherId;
            return Task.FromResult(new LessonHistoryResult<IReadOnlyList<LessonHistoryOption>>(LessonHistoryFailure.None, []));
        }

        public Task<LessonHistoryResult<LessonHistoryDetail>> ReadDetailAsync(Guid teacherId, Guid sessionId,
            LessonHistoryFilter filter, LessonHistoryDetailScope scope, CancellationToken token)
        {
            TeacherId = teacherId;
            SessionId = sessionId;
            Filter = filter;
            DetailScope = scope;
            return Task.FromResult(new LessonHistoryResult<LessonHistoryDetail>(LessonHistoryFailure.NotFound));
        }
    }
}
