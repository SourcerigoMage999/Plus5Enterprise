using System.Text.Json.Serialization;

namespace Plus5.Application.LessonSessions;

public interface ILiveLessonSummaryQuery
{
    Task<LiveLessonSummaryResult> ReadAsync(Guid teacherId, Guid sessionId, LiveLessonSummaryScope scope,
        CancellationToken cancellationToken);
}

public sealed record LiveLessonSummaryScope(Guid? ActivityId = null, Guid? ParticipantId = null,
    int ActivityPage = 1, int ParticipantPage = 1, int HistoryPage = 1)
{
    public const int PageSize = 25;

    public bool IsValid() => ActivityPage is >= 1 and <= 100_000 && ParticipantPage is >= 1 and <= 100_000
        && HistoryPage is >= 1 and <= 100_000 && (HistoryPage == 1 || ActivityId.HasValue);
}

public enum LiveLessonSummaryFailure { None, InvalidPage, NotFound, Busy }

public sealed record LiveLessonSummaryResult(LiveLessonSummaryFailure Failure, LiveLessonSummary? Summary = null);

public sealed record LiveLessonSummary(Guid SessionId, string SessionStatus, long LessonSessionRevision,
    DateTimeOffset ReadAtUtc, Guid BaselinePlanVersionId, int BaselineVersionNumber, string Goal, bool IsGroup,
    LiveLessonSummaryScope Scope, LiveSummaryTime Time, LiveSummaryProgress Progress,
    LiveSummaryCoverage Coverage, LiveSummaryAccuracy Accuracy,
    LiveSummaryPage<LiveSummaryActivity> Activities, LiveSummaryPage<LiveSummaryParticipant> Participants,
    LiveSummaryActivityHistory? History);

public sealed record LiveSummaryPage<T>(IReadOnlyList<T> Items, bool HasNext);

public sealed record LiveSummaryTime(int PlannedTotalMinutes, int PlannedActivitiesMinutes,
    long? ElapsedSeconds, long? OverrunSeconds, long? PlannedRemainingSeconds, int AdHocRemainingMinutes,
    long? MeasuredActiveSeconds);

public sealed record LiveSummaryProgress(LiveSummaryStatusCounts Planned, LiveSummaryStatusCounts AdHoc,
    decimal? FullyCompletedPercent, decimal? PlannedFullyCompletedPercent);

public sealed record LiveSummaryStatusCounts(int Pending, int InProgress, int Paused, int Completed, int Partial, int Skipped)
{
    public int Total => Pending + InProgress + Paused + Completed + Partial + Skipped;
}

public sealed record LiveSummaryCoverage(int ParticipantCount, int ParticipantsWithSubmissionCount,
    int ParticipantsWithoutSubmissionCount, long SubmittedAttemptCount);

public sealed record LiveSummaryAccuracy(string Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? EvaluatedCount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? CorrectCount = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Percent = null);

public sealed record LiveSummaryParticipant(Guid Id, string Name, string SubmissionStatus, long SubmittedAttemptCount,
    LiveSummaryAccuracy Accuracy);

public sealed record LiveSummaryActivity(Guid Id, string Name, string Origin, string Status, string? StatusReason,
    int RuntimeSortOrder, int? PlannedSortOrder, int? PlannedDurationMinutes, int? AdHocDurationMinutes,
    int? ActualStartOrder, DateTimeOffset? StartedAtUtc, DateTimeOffset? CompletedAtUtc, long? MeasuredActiveSeconds);

public sealed record LiveSummaryActivityHistory(Guid ActivityId, LiveSummaryPage<LiveSummaryTransition> Transitions,
    LiveSummaryPage<LiveSummaryPlannedMaterial> PlannedMaterials, LiveSummaryPage<LiveSummaryMaterialUsage> MaterialUsages,
    LiveSummaryPage<LiveSummaryTaskReference> TaskVersions);

public sealed record LiveSummaryTransition(long Revision, DateTimeOffset OccurredAtUtc, string Action);

public sealed record LiveSummaryPlannedMaterial(Guid MaterialVersionId, string? Title, int? Version, bool WasUsed);

public sealed record LiveSummaryMaterialUsage(Guid UsageId, Guid MaterialVersionId, string? Title, int? Version,
    DateTimeOffset StartedAtUtc, DateTimeOffset? EndedAtUtc, string Classification);

public sealed record LiveSummaryTaskReference(Guid UsageId, Guid TaskVersionId, int VersionNumber);
