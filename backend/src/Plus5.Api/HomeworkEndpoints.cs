using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Plus5.Api.Conventions;
using Plus5.Api.Identity;
using Plus5.Application.Homework;

namespace Plus5.Api.LessonSessions;

public static class HomeworkEndpoints
{
    public static void MapHomework(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapVersionOneApi().MapGroup("/homework")
            .RequireAuthorization(IdentityServiceExtensions.TeacherPolicy);
        group.MapGet("", ReadAsync);
        group.MapGet("/options", OptionsAsync);
        group.MapGet("/editor/{id:guid}", GetEditorAsync);
        var writes = group.MapGroup("/editor").AddEndpointFilter(ValidateCsrfAsync)
            .WithMetadata(new RequestSizeLimitAttribute(256 * 1024));
        writes.MapPost("/options", LookupAsync);
        writes.MapPost("/preview", PreviewAsync);
        writes.MapPost("/commands", ExecuteAsync);
    }

    private static async Task<IResult> GetEditorAsync(HttpContext context, Guid id,
        [FromServices] IHomeworkEditor editor, CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return AuthorResponse(await editor.GetAsync(teacherId, id, token));
    }

    private static async Task<IResult> LookupAsync(HttpContext context, [FromBody] HomeworkScope scope,
        [FromServices] IHomeworkEditor editor, CancellationToken token)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return AuthorResponse(await editor.OptionsAsync(teacherId, scope, token));
    }

    private static async Task<IResult> PreviewAsync(HttpContext context, [FromBody] HomeworkCommand command,
        [FromServices] IHomeworkEditor editor, CancellationToken token)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return AuthorResponse(await editor.PreviewAsync(teacherId, command, token));
    }

    private static async Task<IResult> ExecuteAsync(HttpContext context, [FromBody] HomeworkCommand command,
        [FromServices] IHomeworkEditor editor, CancellationToken token)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return AuthorResponse(await editor.ExecuteAsync(teacherId, command, token));
    }

    private static async ValueTask<object?> ValidateCsrfAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        http.Response.Headers.CacheControl = "no-store";
        if (http.Request.ContentLength > 256 * 1024) return TypedResults.StatusCode(413);
        try
        {
            await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.Problem(statusCode: 400, extensions: new Dictionary<string, object?> { ["code"] = "invalid_csrf_token" });
        }
        return await next(context);
    }

    private static IResult AuthorResponse<T>(HomeworkResponse<T> response)
    {
        if (response.Issue == HomeworkIssue.None) return TypedResults.Ok(response.Value);
        if (response.Issue == HomeworkIssue.Missing) return Results.Problem(statusCode: 404);
        var status = response.Issue is HomeworkIssue.Invalid or HomeworkIssue.Empty or HomeworkIssue.BadTime ? 400 : 409;
        return Results.Problem(statusCode: status,
            extensions: new Dictionary<string, object?> { ["code"] = "homework_" + response.Issue.ToString().ToLowerInvariant() });
    }

    private static async Task<IResult> ReadAsync(HttpContext context, [AsParameters] HomeworkFilter filter,
        [FromServices] IHomeworkOverviewQuery query, CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return Respond(await query.ReadAsync(teacherId, filter, token));
    }

    private static async Task<IResult> OptionsAsync(HttpContext context, [FromQuery] string kind, [FromQuery] string? search,
        [FromQuery] Guid? selectedId, [FromServices] IHomeworkOverviewQuery query, CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return Respond(await query.OptionsAsync(teacherId, kind, search, selectedId, token));
    }

    private static IResult Respond<T>(HomeworkResult<T> result) => result.Failure switch
    {
        HomeworkFailure.None => TypedResults.Ok(result.Data),
        HomeworkFailure.Missing => Results.Problem(statusCode: 404),
        _ => Results.Problem(statusCode: 400),
    };
}
