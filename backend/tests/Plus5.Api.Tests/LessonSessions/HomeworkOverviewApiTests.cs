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
using Plus5.Application.Homework;

namespace Plus5.Api.Tests.LessonSessions;

public sealed class HomeworkOverviewApiTests
{
    [Fact]
    public async Task HomeworkOverviewRequiresOwnerAndDisablesCaching()
    {
        var query = new Capture();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddProblemDetails();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddTeacherIdentity(isDevelopment: true, "http://frontend.test");
        builder.Services.PostConfigure<CookieAuthenticationOptions>(IdentityServiceExtensions.CookieScheme,
            settings => settings.Events.OnValidatePrincipal = _ => Task.CompletedTask);
        builder.Services.AddSingleton<IHomeworkOverviewQuery>(query);
        builder.Services.AddSingleton<IHomeworkEditor>(new AuthoringStub());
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
        app.MapHomework();
        await app.StartAsync();
        using var client = app.GetTestClient();
        var teacher = Guid.NewGuid();
        const string path = "/api/v1/homework";
        const string write = path + "/editor/commands";
        using var body = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        using var anonymousWrite = await client.PostAsync(write, body);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        async Task SignInAsync(string kind)
        {
            client.DefaultRequestHeaders.Remove("Cookie");
            using var response = await client.GetAsync($"/test/sign-in/{teacher:D}/{kind}");
            client.DefaultRequestHeaders.Add("Cookie", Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';', 2)[0]);
        }

        await SignInAsync("Student");
        using var forbiddenWrite = await client.PostAsync(write, body);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenWrite.StatusCode);
        using var forbidden = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        await SignInAsync(IdentityClaims.TeacherAccountType);
        using var blocked = await client.PostAsync(write, body);
        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        Assert.True(blocked.Headers.CacheControl?.NoStore);
        using var absent = await client.GetAsync(path + "/editor/" + Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
        Assert.True(absent.Headers.CacheControl?.NoStore);
        using var response = await client.GetAsync(path + $"?teacherId={Guid.NewGuid():D}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.Owner);
        using var options = await client.GetAsync(path + "/options?kind=Student");
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        Assert.True(options.Headers.CacheControl?.NoStore);
    }

    private sealed class AuthoringStub : IHomeworkEditor
    {
        public Task<HomeworkResponse<HomeworkForm>> GetAsync(Guid teacher, Guid id, CancellationToken token) =>
            Task.FromResult(new HomeworkResponse<HomeworkForm>(HomeworkIssue.Missing));

        public Task<HomeworkResponse<HomeworkLookup>> OptionsAsync(Guid teacher, HomeworkScope scope, CancellationToken token) =>
            throw new InvalidOperationException();

        public Task<HomeworkResponse<HomeworkPreview>> PreviewAsync(Guid teacher, HomeworkCommand command, CancellationToken token) =>
            throw new InvalidOperationException();

        public Task<HomeworkResponse<HomeworkReceipt>> ExecuteAsync(Guid teacher, HomeworkCommand command, CancellationToken token) =>
            throw new InvalidOperationException();
    }

    private sealed class Capture : IHomeworkOverviewQuery
    {
        public Guid Owner { get; private set; }

        public Task<HomeworkResult<HomeworkOverview>> ReadAsync(Guid teacherId, HomeworkFilter filter, CancellationToken token)
        {
            Owner = teacherId;
            return Task.FromResult(new HomeworkResult<HomeworkOverview>(HomeworkFailure.Missing));
        }

        public Task<HomeworkResult<IReadOnlyList<HomeworkOption>>> OptionsAsync(Guid teacherId, string kind, string? search,
            Guid? selectedId, CancellationToken token) =>
            Task.FromResult(new HomeworkResult<IReadOnlyList<HomeworkOption>>(HomeworkFailure.None, []));
    }
}
