namespace Plus5.Domain.LessonSessions;

public enum LessonGoalOutcome { Achieved = 1, PartiallyAchieved = 2, NotAchieved = 3, InsufficientlyAssessed = 4 }

public sealed class LessonClosure(
    Guid lessonSessionId, LessonGoalOutcome goalOutcome, string? closureSummary,
    string? observedDifficulties, string? followUpText, string? homeworkSuggestionText)
{
    public const int SummaryLimit = 2000;
    public const int NoteLimit = 1000;

    public Guid LessonSessionId { get; private set; } = lessonSessionId;
    public LessonGoalOutcome GoalOutcome { get; private set; } = goalOutcome;
    public string? ClosureSummary { get; private set; } = closureSummary;
    public string? ObservedDifficulties { get; private set; } = observedDifficulties;
    public string? FollowUpText { get; private set; } = followUpText;
    public string? HomeworkSuggestionText { get; private set; } = homeworkSuggestionText;
}

public sealed class LessonClosureDisposition(
    Guid lessonSessionId, Guid attemptId, Guid? evidenceRootId, string? exclusionReason)
{
    public const int ExclusionReasonLimit = 500;

    public Guid LessonSessionId { get; private set; } = lessonSessionId;
    public Guid AttemptId { get; private set; } = attemptId;
    public Guid? EvidenceRootId { get; private set; } = evidenceRootId;
    public string? ExclusionReason { get; private set; } = exclusionReason;
}
