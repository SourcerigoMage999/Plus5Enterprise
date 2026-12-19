using System.Text.Json.Serialization;

namespace Plus5.Application.LessonSessions;

public interface ILessonHistoryDetailQuery
{
    Task<LessonHistoryResult<LessonHistoryDetail>> ReadDetailAsync(Guid teacherId, Guid sessionId, LessonHistoryFilter filter,
        LessonHistoryDetailScope scope, CancellationToken token);
}

public sealed record LessonHistoryDetailScope(Guid? ActivityId = null, int ActivityPage = 1, int ParticipantPage = 1,
    int HistoryPage = 1, int ManifestPage = 1, int TopicPage = 1, Guid? EvidenceAttemptId = null, int EvidencePage = 1);

public sealed record LessonHistoryDetail(LiveLessonSummary Summary, string? ContextName, Guid? DossierStudentId,
    string GoalOutcome, DateTimeOffset StartedAtUtc, DateTimeOffset CompletedAtUtc, DateTimeOffset? VoidedAtUtc,
    string? VoidReason, string? CalendarStatus, DateTimeOffset? ScheduledStartsAtUtc, DateTimeOffset? ScheduledEndsAtUtc,
    string? ScheduledTimeZoneId, string TimeZoneId, LessonHistoricalNotes Notes, IReadOnlyList<LessonHistoricalAudit> Audit,
    Guid? PreviousSessionId, Guid? NextSessionId, LessonHistoryDetailScope Scope,
    LiveSummaryPage<LessonHistoricalManifestItem> Manifest, LiveSummaryPage<LessonHistoricalTopic> Topics,
    LiveSummaryPage<LessonHistoricalEvidenceEvent>? EvidenceHistory);

public sealed record LessonHistoricalNotes(string? Summary, string? ObservedDifficulties, string? HomeworkSuggestion, string? FollowUp);

public sealed record LessonHistoricalAudit(string Action, DateTimeOffset OccurredAtUtc, long? AppliedRevision);

public sealed record LessonHistoricalManifestItem(Guid AttemptId, string ParticipantName, string ActivityName, Guid UsageId,
    Guid MaterialVersionId, string MaterialTitle, int MaterialVersionNumber, Guid TaskVersionId, string TaskPrompt,
    int TaskVersionNumber, string Disposition, string CurrentValidity, bool FeedbackVisible,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? EvidenceRootId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ExclusionReason);

public sealed record LessonHistoricalTopic(Guid Id, string Name, string ModelCode, string ModelVersion);

public sealed record LessonHistoricalEvidenceEvent(Guid Id, Guid? PredecessorId, string Kind, DateTimeOffset OccurredAtUtc,
    DateTimeOffset RecordedAtUtc, string? ReasonCode, decimal? Score, IReadOnlyList<LessonHistoricalTopic> Targets);
