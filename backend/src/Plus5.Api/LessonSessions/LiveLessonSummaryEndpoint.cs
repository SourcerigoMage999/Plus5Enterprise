using Microsoft.AspNetCore.Mvc;
using Plus5.Api.Identity;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.LessonSessions;

internal static class LiveLessonSummaryEndpoint
{
    public static async Task<IResult> ReadAsync(Guid lessonSessionId, [AsParameters] SummaryParameters parameters,
        HttpContext context, [FromServices] ILiveLessonSummaryQuery query, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();

        var result = await query.ReadAsync(teacherId, lessonSessionId, new(parameters.ActivityId, parameters.ParticipantId,
            parameters.ActivityPage ?? 1, parameters.ParticipantPage ?? 1, parameters.HistoryPage ?? 1), cancellationToken);
        return result.Failure switch
        {
            LiveLessonSummaryFailure.None => TypedResults.Ok(result.Summary!),
            LiveLessonSummaryFailure.InvalidPage => Problem(400, "live_lesson_summary_invalid_page"),
            LiveLessonSummaryFailure.NotFound => Problem(404, "live_lesson_summary_not_found"),
            _ => Problem(503, "live_lesson_summary_busy"),
        };
    }

    private static IResult Problem(int status, string code) => Results.Problem(
        statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });

    internal sealed record SummaryParameters([FromQuery] Guid? ActivityId, [FromQuery] Guid? ParticipantId,
        [FromQuery] int? ActivityPage, [FromQuery] int? ParticipantPage, [FromQuery] int? HistoryPage);
}
