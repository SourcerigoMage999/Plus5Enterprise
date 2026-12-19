using Microsoft.AspNetCore.Mvc;
using Plus5.Api.Identity;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.LessonSessions;

internal static class LessonHistoryEndpoint
{
    public static async Task<IResult> DetailAsync(Guid lessonSessionId, [AsParameters] LessonHistoryFilter filter,
        [AsParameters] DetailParameters parameters, HttpContext context, [FromServices] ILessonHistoryDetailQuery query,
        CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return Respond(await query.ReadDetailAsync(teacherId, lessonSessionId, filter, new(parameters.ActivityId,
            parameters.ActivityPage ?? 1, parameters.ParticipantPage ?? 1, parameters.HistoryPage ?? 1, parameters.ManifestPage ?? 1,
            parameters.TopicPage ?? 1, parameters.EvidenceAttemptId, parameters.EvidencePage ?? 1), token));
    }

    public static async Task<IResult> ReadAsync([AsParameters] LessonHistoryFilter filter, HttpContext context,
        [FromServices] ILessonHistoryQuery query, CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return Respond(await query.ReadAsync(teacherId, filter, token));
    }

    public static async Task<IResult> OptionsAsync([FromQuery] string kind, [FromQuery] string? search,
        [FromQuery] Guid? selectedId, HttpContext context, [FromServices] ILessonHistoryQuery query, CancellationToken token)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return Respond(await query.OptionsAsync(teacherId, kind, search, selectedId, token));
    }

    private static IResult Respond<T>(LessonHistoryResult<T> result) => result.Failure switch
    {
        LessonHistoryFailure.None => TypedResults.Ok(result.Value),
        LessonHistoryFailure.Invalid => Problem(400, "lesson_history_invalid_filter"),
        LessonHistoryFailure.NotFound => Problem(404, "lesson_history_not_found"),
        _ => Problem(503, "lesson_history_busy"),
    };

    private static IResult Problem(int status, string code) => Results.Problem(
        statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });

    internal sealed record DetailParameters(Guid? ActivityId, int? ActivityPage, int? ParticipantPage,
        int? HistoryPage, int? ManifestPage, int? TopicPage, Guid? EvidenceAttemptId, int? EvidencePage);
}
