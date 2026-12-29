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
