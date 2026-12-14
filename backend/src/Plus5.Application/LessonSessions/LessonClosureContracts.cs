using System.Text.Json.Serialization;

namespace Plus5.Application.LessonSessions;

public interface ILessonClosureService
{
    Task<LessonClosureResult<LessonClosurePreview>> PreviewAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token);
    Task<LessonClosureResult<LessonClosureRecord>> RecordAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token);
    Task<LessonClosureResult<LessonClosureReceipt>> CompleteAsync(Guid teacherId, Guid sessionId, CompleteLessonRequest request, CancellationToken token);
    Task<LessonClosureResult<LessonClosureReceipt>> VoidAsync(Guid teacherId, Guid sessionId, VoidLessonRequest request, CancellationToken token);
}

public enum LessonClosureFailure
{
    None, Invalid, NotFound, StaleRevision, OperationMismatch, Terminal, UnresolvedActivities,
    CalendarConflict, EvidenceIneligible, EvidenceConflict, RepairRequired, Busy,
}

public sealed record LessonClosureResult<T>(LessonClosureFailure Failure, T? Value = default);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CompleteLessonRequest(Guid OperationId, long ExpectedRevision, bool Confirmed, string GoalOutcome,
    bool ExcludeUnselected, IReadOnlyList<LessonEvidenceChoice?>? EvidenceChoices,
    string? ClosureSummary, string? ObservedDifficulties, string? FollowUpText, string? HomeworkSuggestionText);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LessonEvidenceChoice(Guid AttemptId, string Disposition, string? AssistanceLevel, string? ExclusionReason);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VoidLessonRequest(Guid OperationId, long ExpectedRevision, string VoidReason,
    bool Confirmed, bool ConfirmedEvidenceInvalidation);

public sealed record LessonClosureReceipt(Guid SessionId, Guid OperationId, long Revision, string Status, DateTimeOffset CommittedAtUtc);

public sealed record LessonClosurePreview(Guid SessionId, long Revision, Guid PlanVersionId, int VersionNumber,
    string Goal, int PlannedTargetMinutes, IReadOnlyList<ClosureActivity> Activities,
    int UnresolvedActivities, int UnpublishedDeferredCandidates, int CandidateCount,
    int Page, bool HasNext, IReadOnlyList<ClosureCandidate> Candidates);

public sealed record ClosureActivity(Guid Id, string Name, int? PlannedOrder, int? PlannedMinutes,
    int RuntimeOrder, string Status, string? StatusReason);

public sealed record ClosureCandidate(Guid AttemptId, Guid ParticipantId, string ParticipantName, Guid ActivityId, string ActivityName,
    Guid MaterialUsageId, Guid MaterialVersionId, string MaterialTitle, int MaterialVersionNumber,
    Guid TaskVersionId, int TaskVersionNumber, string TaskPrompt, string Eligibility,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? EffectiveScore);

public sealed record LessonClosureRecord(Guid SessionId, Guid PlanVersionId, Guid? CalendarSessionId, long Revision, string Status,
    string GoalOutcome, DateTimeOffset CompletedAtUtc, DateTimeOffset? VoidedAtUtc, string? VoidReason,
    string? ClosureSummary, string? ObservedDifficulties, string? FollowUpText, string? HomeworkSuggestionText,
    int Page, bool HasNext, IReadOnlyList<ClosureManifestItem> EvidenceManifest);

public sealed record ClosureManifestItem(Guid AttemptId, Guid ParticipantId, Guid ActivityId, Guid MaterialUsageId,
    Guid MaterialVersionId, Guid TaskVersionId, Guid? EvidenceRootId, string? ExclusionReason);
