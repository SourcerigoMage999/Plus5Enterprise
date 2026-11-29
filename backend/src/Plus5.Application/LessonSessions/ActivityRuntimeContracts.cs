namespace Plus5.Application.LessonSessions;

public enum ActivityRuntimeFailure
{
    None = 0,
    Invalid = 1,
    NotFound = 2,
    ConcurrencyConflict = 3,
    OperationMismatch = 4,
    InvalidLifecycle = 5,
    AttemptLimitReached = 6,
    TaskCompleted = 7,
    MaterialUnavailable = 8,
}

public enum ActivityTransitionAction
{
    Start = 1,
    Pause = 2,
    Resume = 3,
    Complete = 4,
    Partial = 5,
    Skip = 6,
}

public sealed record ActivityRuntimeResult(
    ActivityRuntimeFailure Failure,
    long? Revision = null,
    DateTimeOffset? CommittedAtUtc = null,
    StudentAttemptView? Attempt = null,
    bool Created = false);

public sealed record RuntimeKnowledgeBlockView(Guid Id, string Name, int DurationMinutes);

public sealed record RuntimeInstructionView(string Title, string? Description, int SlideCount,
    int SlideNumber, IReadOnlyList<RuntimeInstructionElementView> Elements);

public sealed record RuntimeInstructionElementView(string Kind, string? Text,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public interface IActivityRuntimeService
{
    Task<IReadOnlyList<RuntimeKnowledgeBlockView>?> GetKnowledgeBlocksAsync(
        Guid teacherId, Guid lessonSessionId, CancellationToken cancellationToken);

    Task<RuntimeInstructionView?> GetInstructionAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, int slideNumber, CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> TransitionAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, ActivityTransitionAction action, string? feedbackMode,
        Guid? materialVersionId, string? reason, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> AddAdHocAsync(Guid teacherId, Guid lessonSessionId,
        string name, string? studentInstructions, int durationMinutes,
        Guid? knowledgeBlockVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> ChangeMaterialAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid materialVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> SelectTaskAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid assessableTaskVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> SubmitAttemptAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid participantId, Guid assessableTaskVersionId,
        string selectedOptionKey, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> ReleaseFeedbackAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken);

    Task<ActivityRuntimeResult> CorrectAttemptAsync(Guid teacherId, Guid lessonSessionId,
        Guid attemptId, string selectedOptionKey, string reason, Guid operationId,
        long expectedRevision, CancellationToken cancellationToken);
}
