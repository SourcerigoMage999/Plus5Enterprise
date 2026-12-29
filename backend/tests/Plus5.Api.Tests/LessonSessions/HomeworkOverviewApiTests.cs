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
        await SignInAsync(IdentityClaims.TeacherAccountType);
        using var response = await client.GetAsync(path + $"?teacherId={Guid.NewGuid():D}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(teacher, query.Owner);
        using var options = await client.GetAsync(path + "/options?kind=Student");
        Assert.Equal(HttpStatusCode.OK, options.StatusCode);
        Assert.True(options.Headers.CacheControl?.NoStore);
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
