namespace Plus5.Application.LessonSessions;

public sealed record LessonSessionActivityView(
    Guid Id,
    Guid? SourceLessonActivityId,
    int SortOrder,
    string Origin,
    string Status,
    string Name,
    string Purpose,
    int DurationMinutes,
    string WorkMode,
    string? Description,
    string? StudentInstructions,
    bool ShowStudentInstructionsOnBoard,
    bool ShowProgressOnBoard,
    string FeedbackMode,
    DateTimeOffset? FeedbackReleasedAtUtc,
    Guid? CurrentMaterialVersionId,
    Guid? CurrentAssessableTaskVersionId,
    string? StatusReason,
    IReadOnlyList<Guid> MaterialVersionIds,
    IReadOnlyList<Guid> AssessableTaskVersionIds,
    IReadOnlyList<LessonSessionMaterialOptionView> PlannedMaterials,
    IReadOnlyList<LessonSessionMaterialUsageView> MaterialUsages,
    IReadOnlyList<LessonSessionTaskView> Tasks,
    IReadOnlyList<StudentAttemptView> Attempts,
    IReadOnlyList<LessonSessionProgressView> Progress);

public sealed record LessonSessionMaterialOptionView(Guid Id, string Title, int VersionNumber);

public sealed record LessonSessionProgressView(Guid ParticipantId, int CompletedTasks,
    int AvailableTasks, int? CorrectTasks);

public sealed record LessonSessionParticipantView(
    Guid Id,
    Guid StudentId,
    string Name);

public sealed record LessonSessionMaterialUsageView(
    Guid Id,
    Guid MaterialVersionId,
    string Title,
    int VersionNumber,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? EndedAtUtc);

public sealed record LessonSessionTaskOptionView(string Key, string Text);

public sealed record LessonSessionTaskView(
    Guid Id,
    Guid MaterialVersionId,
    int SortOrder,
    string Prompt,
    string TaskTypeCode,
    decimal MaxPoints,
    IReadOnlyList<LessonSessionTaskOptionView> Options);

public sealed record StudentAttemptView(
    Guid Id,
    Guid LessonSessionActivityId,
    Guid LessonSessionParticipantId,
    Guid StudentId,
    Guid AssessableTaskVersionId,
    int AttemptNumber,
    string SelectedOptionKey,
    bool? IsCorrect,
    decimal? EarnedPoints,
    decimal MaxPoints,
    DateTimeOffset SubmittedAtUtc);

public sealed record LessonSessionView(
    Guid Id,
    Guid LessonPlanId,
    Guid LessonPlanVersionId,
    int LessonPlanVersionNumber,
    Guid? CalendarSessionId,
    string ParticipantType,
    string ParticipantName,
    string Goal,
    string Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? ScheduledStartsAtUtc,
    DateTimeOffset? ScheduledEndsAtUtc,
    string? ScheduledTimeZoneId,
    DateTimeOffset LastCommittedAtUtc,
    long Revision,
    string RowVersion,
    IReadOnlyList<LessonSessionParticipantView> Participants,
    IReadOnlyList<LessonSessionActivityView> Activities);

public sealed record ActiveLessonSessionView(
    Guid Id,
    Guid LessonPlanId,
    Guid LessonPlanVersionId,
    Guid? CalendarSessionId,
    string ParticipantType,
    string ParticipantName,
    string Goal,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastCommittedAtUtc,
    long Revision,
    int ActivityCount);

public enum LessonSessionFailure
{
    None = 0,
    Invalid = 1,
    NotFound = 2,
    NotReady = 3,
    CalendarUnavailable = 4,
    ActiveConflict = 5,
    OperationMismatch = 6,
    ConcurrencyConflict = 7,
    InvalidMutation = 8,
}

public sealed record LessonSessionResult(
    LessonSessionView? View,
    LessonSessionFailure Failure,
    bool Created = false);

public interface ILessonSessionService
{
    Task<LessonSessionResult> StartAsync(Guid teacherId, Guid lessonPlanId,
        Guid lessonPlanVersionId, Guid? calendarSessionId, Guid operationId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ActiveLessonSessionView>> GetActiveAsync(Guid teacherId,
        CancellationToken cancellationToken);

    Task<LessonSessionResult> GetAsync(Guid teacherId, Guid lessonSessionId,
        CancellationToken cancellationToken);

    Task<LessonSessionResult> ReorderTimelineAsync(Guid teacherId, Guid lessonSessionId,
        Guid operationId, long expectedRevision, IReadOnlyList<Guid> activityIds,
        CancellationToken cancellationToken);
}
