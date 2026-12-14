using Microsoft.AspNetCore.Mvc;
using Plus5.Api.Identity;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.LessonSessions;

internal static class LessonClosureEndpoint
{
    public static Task<IResult> PreviewAsync(Guid lessonSessionId, int? page, HttpContext context,
        [FromServices] ILessonClosureService service, CancellationToken token) =>
        ExecuteAsync(context, id => service.PreviewAsync(id, lessonSessionId, page ?? 1, token));

    public static Task<IResult> RecordAsync(Guid lessonSessionId, int? page, HttpContext context,
        [FromServices] ILessonClosureService service, CancellationToken token) =>
        ExecuteAsync(context, id => service.RecordAsync(id, lessonSessionId, page ?? 1, token));

    public static Task<IResult> CompleteAsync(Guid lessonSessionId, [FromBody] CompleteLessonRequest request,
        HttpContext context, [FromServices] ILessonClosureService service, CancellationToken token) =>
        ExecuteAsync(context, id => service.CompleteAsync(id, lessonSessionId, request, token));

    public static Task<IResult> VoidAsync(Guid lessonSessionId, [FromBody] VoidLessonRequest request,
        HttpContext context, [FromServices] ILessonClosureService service, CancellationToken token) =>
        ExecuteAsync(context, id => service.VoidAsync(id, lessonSessionId, request, token));

    private static async Task<IResult> ExecuteAsync<T>(HttpContext context, Func<Guid, Task<LessonClosureResult<T>>> execute)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        var result = await execute(teacherId);
        if (result.Failure == LessonClosureFailure.None) return TypedResults.Ok(result.Value);
        var (status, code) = result.Failure switch
        {
            LessonClosureFailure.Invalid => (400, "lesson_closure_invalid_request"),
            LessonClosureFailure.NotFound => (404, "lesson_closure_not_found"),
            LessonClosureFailure.StaleRevision => (409, "lesson_closure_stale_revision"),
            LessonClosureFailure.OperationMismatch => (409, "lesson_closure_operation_mismatch"),
            LessonClosureFailure.Terminal => (409, "lesson_closure_lifecycle_conflict"),
            LessonClosureFailure.UnresolvedActivities => (409, "lesson_closure_unresolved_activities"),
            LessonClosureFailure.CalendarConflict => (409, "lesson_closure_calendar_conflict"),
            LessonClosureFailure.EvidenceIneligible => (422, "lesson_closure_evidence_ineligible"),
            LessonClosureFailure.EvidenceConflict => (409, "lesson_closure_evidence_conflict"),
            LessonClosureFailure.RepairRequired => (409, "lesson_closure_repair_required"),
            _ => (503, "lesson_closure_busy"),
        };
        return Results.Problem(statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
    }
}
