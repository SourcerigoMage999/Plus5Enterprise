namespace Plus5.Application.LessonSessions;

public interface ILessonHistoryQuery
{
    Task<LessonHistoryResult<LessonHistoryPage>> ReadAsync(Guid teacherId, LessonHistoryFilter filter, CancellationToken token);
    Task<LessonHistoryResult<IReadOnlyList<LessonHistoryOption>>> OptionsAsync(Guid teacherId, string kind, string? search,
        Guid? selectedId, CancellationToken token);
}

public sealed record LessonHistoryFilter(string? Search = null, Guid? StudentId = null, Guid? GroupId = null,
    DateOnly? From = null, DateOnly? Through = null, string? Status = null, string? GoalOutcome = null,
    string? Kind = null, Guid? ProgramId = null, Guid? SchoolGradeId = null, Guid? KnowledgeComponentId = null,
    Guid? MaterialVersionId = null, bool? HasDifficulty = null, bool? HasHomeworkSuggestion = null,
    bool? HasFollowUp = null, bool? OldestFirst = null, int? PageSize = null, string? Cursor = null);

public enum LessonHistoryFailure { None, Invalid, NotFound, Busy }

public sealed record LessonHistoryResult<T>(LessonHistoryFailure Failure, T? Value = default);

public sealed record LessonHistoryPage(IReadOnlyList<LessonHistoryRow> Items, int TotalCount, string? NextCursor,
    string? ContextName, string TimeZoneId, LessonHistoryOverview Overview);

public sealed record LessonHistoryRow(Guid LessonSessionId, string PlanGoal, Guid LessonPlanVersionId,
    string? ContextName, bool IsGroup, string? Topic, string? MaterialProgram, string? MaterialGrade, string Status,
    string GoalOutcome, DateTimeOffset StartedAtUtc, DateTimeOffset CompletedAtUtc, long ElapsedSeconds,
    DateTimeOffset? ScheduledStartsAtUtc, DateTimeOffset? ScheduledEndsAtUtc, string? ScheduledTimeZoneId,
    LiveSummaryAccuracy Accuracy, bool ParticipantAccuracy);

public sealed record LessonHistoryOverview(DateOnly From, DateOnly Through, int Completed, int Achieved,
    int PartiallyAchieved, int NotAchieved, int InsufficientlyAssessed, double? AverageElapsedSeconds);

public sealed record LessonHistoryOption(Guid Id, string Label);
