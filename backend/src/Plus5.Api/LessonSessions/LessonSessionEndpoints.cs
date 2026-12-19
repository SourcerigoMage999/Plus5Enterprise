using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Plus5.Api.Conventions;
using Plus5.Api.Identity;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.LessonSessions;

public static class LessonSessionEndpoints
{
    private const int RuntimeBodyLimit = 16 * 1024;

    public static IEndpointRouteBuilder MapLessonSessions(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapVersionOneApi()
            .MapPost("/lesson-plans/{lessonPlanId:guid}/lesson-sessions/start", StartAsync)
            .RequireAuthorization(IdentityServiceExtensions.TeacherPolicy)
            .AddEndpointFilter(ValidateCsrfAsync);

        var group = endpoints.MapVersionOneApi().MapGroup("/lesson-sessions")
            .RequireAuthorization(IdentityServiceExtensions.TeacherPolicy);
        group.MapGet("/active", ActiveAsync);
        group.MapGet("/history", LessonHistoryEndpoint.ReadAsync);
        group.MapGet("/history/options", LessonHistoryEndpoint.OptionsAsync);
        group.MapGet("/{lessonSessionId:guid}/history", LessonHistoryEndpoint.DetailAsync);
        group.MapGet("/{lessonSessionId:guid}", GetAsync);
        group.MapGet("/{lessonSessionId:guid}/live-summary", LiveLessonSummaryEndpoint.ReadAsync);
        group.MapGet("/{lessonSessionId:guid}/closure-preview", LessonClosureEndpoint.PreviewAsync);
        group.MapGet("/{lessonSessionId:guid}/closure-record", LessonClosureEndpoint.RecordAsync);
        group.MapPost("/{lessonSessionId:guid}/complete", LessonClosureEndpoint.CompleteAsync)
            .WithMetadata(new RequestSizeLimitAttribute(4 * 1024 * 1024))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/void", LessonClosureEndpoint.VoidAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapGet("/{lessonSessionId:guid}/participants/{participantId:guid}/diagnostic", StudentDiagnosticEndpoint.ReadAsync);
        group.MapGet("/{lessonSessionId:guid}/knowledge-blocks", GetRuntimeKnowledgeBlocksAsync);
        group.MapGet("/{lessonSessionId:guid}/activities/{activityId:guid}/instruction", GetRuntimeInstructionAsync);
        group.MapPost("/{lessonSessionId:guid}/mutations", MutateAsync)
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/{activityId:guid}/transition", TransitionActivityAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/ad-hoc", AddAdHocActivityAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/{activityId:guid}/material", ChangeMaterialAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/{activityId:guid}/task", SelectTaskAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/{activityId:guid}/attempts", SubmitAttemptAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/activities/{activityId:guid}/feedback/release", ReleaseFeedbackAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        group.MapPost("/{lessonSessionId:guid}/attempts/{attemptId:guid}/corrections", CorrectAttemptAsync)
            .WithMetadata(new RequestSizeLimitAttribute(RuntimeBodyLimit))
            .AddEndpointFilter(ValidateCsrfAsync);
        return endpoints;
    }

    private static async Task<IResult> StartAsync(Guid lessonPlanId, [FromBody] StartRequest request,
        HttpContext context, ILessonSessionService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        var result = await service.StartAsync(teacherId, lessonPlanId,
            request.LessonPlanVersionId, request.CalendarSessionId,
            request.StartOperationId, cancellationToken);
        if (result.Failure != LessonSessionFailure.None) return ToFailure(result.Failure);
        return Results.Json(result.View, statusCode: result.Created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    private static async Task<IResult> ActiveAsync(HttpContext context,
        ILessonSessionService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return TypedResults.Ok(await service.GetActiveAsync(teacherId, cancellationToken));
    }

    private static async Task<IResult> GetAsync(Guid lessonSessionId, HttpContext context,
        ILessonSessionService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        var result = await service.GetAsync(teacherId, lessonSessionId, cancellationToken);
        return result.Failure == LessonSessionFailure.None
            ? TypedResults.Ok(result.View)
            : ToFailure(result.Failure);
    }

    private static async Task<IResult> MutateAsync(Guid lessonSessionId,
        [FromBody] MutationRequest request, HttpContext context,
        ILessonSessionService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        if (!string.Equals(request.Type, "ReorderTimeline", StringComparison.Ordinal)
            || request.ActivityIds is null || request.ActivityIds.Count is < 1 or > 200)
            return ToFailure(LessonSessionFailure.InvalidMutation);
        var result = await service.ReorderTimelineAsync(teacherId, lessonSessionId,
            request.OperationId, request.ExpectedRevision, request.ActivityIds,
            cancellationToken);
        return result.Failure == LessonSessionFailure.None
            ? TypedResults.Ok(result.View)
            : ToFailure(result.Failure);
    }

    private static IResult ToFailure(LessonSessionFailure failure) => failure switch
    {
        LessonSessionFailure.Invalid => Problem(400, "lesson_session_invalid_request"),
        LessonSessionFailure.NotFound => Problem(404, "lesson_session_not_found"),
        LessonSessionFailure.NotReady => Problem(409, "lesson_session_plan_not_ready"),
        LessonSessionFailure.CalendarUnavailable => Problem(409, "lesson_session_calendar_unavailable"),
        LessonSessionFailure.ActiveConflict => Problem(409, "lesson_session_active_conflict"),
        LessonSessionFailure.OperationMismatch => Problem(409, "lesson_session_operation_mismatch"),
        LessonSessionFailure.ConcurrencyConflict => Problem(409, "lesson_session_concurrency_conflict"),
        LessonSessionFailure.InvalidMutation => Problem(422, "lesson_session_invalid_mutation"),
        _ => Problem(409, "lesson_session_conflict"),
    };

    private static async Task<IResult> GetRuntimeKnowledgeBlocksAsync(Guid lessonSessionId,
        HttpContext context, IActivityRuntimeService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        var items = await service.GetKnowledgeBlocksAsync(teacherId, lessonSessionId, cancellationToken);
        return items is null ? RuntimeProblem(ActivityRuntimeFailure.NotFound) : TypedResults.Ok(items);
    }

    private static async Task<IResult> GetRuntimeInstructionAsync(Guid lessonSessionId, Guid activityId,
        int slide, HttpContext context, IActivityRuntimeService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        var result = await service.GetInstructionAsync(teacherId, lessonSessionId, activityId, slide, cancellationToken);
        return result is null ? RuntimeProblem(ActivityRuntimeFailure.NotFound) : TypedResults.Ok(result);
    }

    private static async Task<IResult> TransitionActivityAsync(Guid lessonSessionId,
        Guid activityId, ActivityTransitionRequest request, HttpContext context,
        IActivityRuntimeService service, CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        if (!Enum.TryParse<ActivityTransitionAction>(request.Action, true, out var action)
            || !string.Equals(request.Action, action.ToString(), StringComparison.OrdinalIgnoreCase)
            || request.FeedbackMode is not (null or "Immediate" or "Deferred"))
            return RuntimeProblem(ActivityRuntimeFailure.Invalid);
        return MapRuntime(await service.TransitionAsync(teacherId, lessonSessionId, activityId,
            action, request.FeedbackMode, request.MaterialVersionId, request.Reason,
            request.OperationId, request.ExpectedRevision, cancellationToken));
    }

    private static async Task<IResult> AddAdHocActivityAsync(Guid lessonSessionId,
        AddAdHocActivityRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.AddAdHocAsync(teacherId, lessonSessionId, request.Name,
            request.StudentInstructions, request.DurationMinutes, request.KnowledgeBlockVersionId,
            request.OperationId, request.ExpectedRevision, cancellationToken));
    }

    private static async Task<IResult> ChangeMaterialAsync(Guid lessonSessionId, Guid activityId,
        MaterialMutationRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.ChangeMaterialAsync(teacherId, lessonSessionId, activityId,
            request.MaterialVersionId, request.OperationId, request.ExpectedRevision,
            cancellationToken));
    }

    private static async Task<IResult> SelectTaskAsync(Guid lessonSessionId, Guid activityId,
        TaskMutationRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.SelectTaskAsync(teacherId, lessonSessionId, activityId,
            request.AssessableTaskVersionId, request.OperationId, request.ExpectedRevision,
            cancellationToken));
    }

    private static async Task<IResult> SubmitAttemptAsync(Guid lessonSessionId, Guid activityId,
        SubmitAttemptRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.SubmitAttemptAsync(teacherId, lessonSessionId, activityId,
            request.ParticipantId, request.AssessableTaskVersionId, request.SelectedOptionKey,
            request.OperationId, request.ExpectedRevision, cancellationToken));
    }

    private static async Task<IResult> ReleaseFeedbackAsync(Guid lessonSessionId, Guid activityId,
        RevisionMutationRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.ReleaseFeedbackAsync(teacherId, lessonSessionId, activityId,
            request.OperationId, request.ExpectedRevision, cancellationToken));
    }

    private static async Task<IResult> CorrectAttemptAsync(Guid lessonSessionId, Guid attemptId,
        CorrectAttemptRequest request, HttpContext context, IActivityRuntimeService service,
        CancellationToken cancellationToken)
    {
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        return MapRuntime(await service.CorrectAttemptAsync(teacherId, lessonSessionId, attemptId,
            request.SelectedOptionKey, request.Reason, request.OperationId,
            request.ExpectedRevision, cancellationToken));
    }

    private static IResult MapRuntime(ActivityRuntimeResult result) => result.Failure == ActivityRuntimeFailure.None
        ? Results.Json(result, statusCode: result.Created ? StatusCodes.Status201Created : StatusCodes.Status200OK)
        : RuntimeProblem(result.Failure);

    private static IResult RuntimeProblem(ActivityRuntimeFailure failure) => failure switch
    {
        ActivityRuntimeFailure.Invalid => Problem(400, "activity_runtime_invalid_request"),
        ActivityRuntimeFailure.NotFound => Problem(404, "activity_runtime_not_found"),
        ActivityRuntimeFailure.ConcurrencyConflict => Problem(409, "activity_runtime_concurrency_conflict"),
        ActivityRuntimeFailure.OperationMismatch => Problem(409, "activity_runtime_operation_mismatch"),
        ActivityRuntimeFailure.AttemptLimitReached => Problem(422, "activity_runtime_attempt_limit_reached"),
        ActivityRuntimeFailure.TaskCompleted => Problem(422, "activity_runtime_task_completed"),
        ActivityRuntimeFailure.MaterialUnavailable => Problem(422, "activity_runtime_material_unavailable"),
        _ => Problem(422, "activity_runtime_invalid_lifecycle"),
    };

    private static async ValueTask<object?> ValidateCsrfAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>()
                .ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Problem(400, "invalid_csrf_token");
        }
        return await next(context);
    }

    private static IResult Problem(int status, string code) => Results.Problem(
        statusCode: status,
        title: "Lesson Session request could not be completed.",
        extensions: new Dictionary<string, object?> { ["code"] = code });

    public sealed record StartRequest
    {
        [Required] public Guid LessonPlanVersionId { get; init; }
        public Guid? CalendarSessionId { get; init; }
        [Required] public Guid StartOperationId { get; init; }
    }

    public sealed record MutationRequest
    {
        [Required, StringLength(40)] public string Type { get; init; } = string.Empty;
        [Required] public Guid OperationId { get; init; }
        [Range(1, long.MaxValue)] public long ExpectedRevision { get; init; }
        public IReadOnlyList<Guid>? ActivityIds { get; init; }
    }

    public abstract record RuntimeWriteRequest
    {
        [Required] public Guid OperationId { get; init; }
        [Range(1, long.MaxValue)] public long ExpectedRevision { get; init; }
    }

    public sealed record ActivityTransitionRequest : RuntimeWriteRequest
    {
        [Required, StringLength(16)] public string Action { get; init; } = string.Empty;
        [StringLength(16)] public string? FeedbackMode { get; init; }
        public Guid? MaterialVersionId { get; init; }
        [StringLength(500)] public string? Reason { get; init; }
    }

    public sealed record AddAdHocActivityRequest : RuntimeWriteRequest
    {
        [Required, StringLength(160)] public string Name { get; init; } = string.Empty;
        [StringLength(1000)] public string? StudentInstructions { get; init; }
        [Range(1, 480)] public int DurationMinutes { get; init; }
        public Guid? KnowledgeBlockVersionId { get; init; }
    }

    public sealed record MaterialMutationRequest : RuntimeWriteRequest
    {
        [Required] public Guid MaterialVersionId { get; init; }
    }

    public sealed record TaskMutationRequest : RuntimeWriteRequest
    {
        [Required] public Guid AssessableTaskVersionId { get; init; }
    }

    public sealed record SubmitAttemptRequest : RuntimeWriteRequest
    {
        [Required] public Guid ParticipantId { get; init; }
        [Required] public Guid AssessableTaskVersionId { get; init; }
        [Required, StringLength(1, MinimumLength = 1)] public string SelectedOptionKey { get; init; } = string.Empty;
    }

    public sealed record RevisionMutationRequest : RuntimeWriteRequest;

    public sealed record CorrectAttemptRequest : RuntimeWriteRequest
    {
        [Required, StringLength(1, MinimumLength = 1)] public string SelectedOptionKey { get; init; } = string.Empty;
        [Required, StringLength(500, MinimumLength = 1)] public string Reason { get; init; } = string.Empty;
    }
}
