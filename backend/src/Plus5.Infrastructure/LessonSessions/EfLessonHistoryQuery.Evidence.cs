using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.LessonSessions;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonHistoryQuery
{
    private const string LessonEvidenceSource = "LESSON_QUICK_CHECK_ATTEMPT";

    private IQueryable<ManifestSource> HistoryManifest(Guid teacherId, Guid sessionId) =>
        from entry in db.LessonClosureDispositions.AsNoTracking()
        join attempt in db.StudentAttempts.AsNoTracking() on entry.AttemptId equals attempt.Id
        join participant in db.LessonSessionParticipants.AsNoTracking() on attempt.LessonSessionParticipantId equals participant.Id
        join student in db.Students.AsNoTracking() on participant.StudentId equals student.Id
        join activity in db.LessonSessionActivities.AsNoTracking() on attempt.LessonSessionActivityId equals activity.Id
        where entry.LessonSessionId == sessionId && attempt.LessonSessionId == sessionId
            && participant.LessonSessionId == sessionId && activity.LessonSessionId == sessionId
            && participant.TeacherAccountId == teacherId && student.TeacherAccountId == teacherId && attempt.StudentId == student.Id
        select new ManifestSource { Entry = entry, Attempt = attempt, Name = student.FirstName + " " + student.LastName,
            Activity = activity, Visible = activity.FeedbackMode != LessonSessionFeedbackMode.Deferred || activity.FeedbackReleasedAtUtc != null };

    private async Task<LiveSummaryPage<LessonHistoricalManifestItem>> ReadManifestAsync(Guid teacherId, Guid sessionId,
        int page, CancellationToken token)
    {
        var rows = await (
            from source in HistoryManifest(teacherId, sessionId)
            join task in db.AssessableTaskVersions.AsNoTracking() on source.Attempt.AssessableTaskVersionId equals task.Id
            join version in db.MaterialVersions.AsNoTracking() on source.Attempt.MaterialVersionId equals version.Id
            join root in db.EvidenceEvents.AsNoTracking() on source.Entry.EvidenceRootId equals (Guid?)root.Id into roots
            from root in roots.DefaultIfEmpty()
            let validRoot = root != null && root.Kind == EvidenceEventKind.Observation && root.SourceKind == LessonEvidenceSource
                && root.SourceId == source.Attempt.Id && root.StudentId == source.Attempt.StudentId
            orderby source.Activity.SortOrder, source.Name, source.Attempt.Id
            select new LessonHistoricalManifestItem(source.Attempt.Id, source.Name, source.Activity.Name,
                source.Attempt.MaterialUsageId, version.Id, version.Title, version.VersionNumber, task.Id, task.Prompt, task.VersionNumber,
                source.Entry.EvidenceRootId != null && source.Visible ? "Included" : "Excluded",
                !source.Visible || source.Entry.EvidenceRootId == null ? "NotApplicable" : !validRoot ? "Unavailable"
                    : db.EvidenceEvents.Any(entry => entry.StudentId == root!.StudentId && entry.SourceKind == root.SourceKind
                        && entry.SourceId == root.SourceId && entry.Kind == EvidenceEventKind.Invalidation) ? "Invalidated" : "Valid",
                source.Visible, source.Visible && validRoot ? source.Entry.EvidenceRootId : null,
                source.Visible ? source.Entry.ExclusionReason : null))
            .Skip(DetailOffset(page)).Take(DetailPageSize + 1).ToListAsync(token);
        return DetailPage(rows);
    }

    private async Task<LiveSummaryPage<LessonHistoricalEvidenceEvent>?> ReadLineageAsync(Guid teacherId, Guid sessionId,
        Guid attemptId, int page, CancellationToken token)
    {
        var root = await (from source in HistoryManifest(teacherId, sessionId)
                          join entry in db.EvidenceEvents.AsNoTracking() on source.Entry.EvidenceRootId equals (Guid?)entry.Id
                          where source.Attempt.Id == attemptId && source.Visible && entry.Kind == EvidenceEventKind.Observation
                            && entry.SourceKind == LessonEvidenceSource && entry.SourceId == attemptId && entry.StudentId == source.Attempt.StudentId
                          select new { entry.StudentId, entry.SourceId, entry.SourceKind }).SingleOrDefaultAsync(token);
        if (root is null) return null;

        var events = await db.EvidenceEvents.AsNoTracking().Where(item => item.StudentId == root.StudentId
                && item.SourceId == root.SourceId && item.SourceKind == root.SourceKind)
            .OrderBy(item => item.RecordedAtUtc).ThenBy(item => item.Kind).ThenBy(item => item.Id)
            .Skip(DetailOffset(page)).Take(DetailPageSize + 1)
            .Select(item => new { item.Id, item.SupersedesEvidenceEventId, item.Kind, item.OccurredAtUtc, item.RecordedAtUtc,
                item.ReasonCode, item.PerformanceScore }).ToListAsync(token);
        var ids = events.Take(DetailPageSize).Select(item => item.Id).ToArray();
        var targets = await (from link in db.EvidenceEventKnowledgeComponents.AsNoTracking()
                             join topic in db.KnowledgeComponents.AsNoTracking() on link.KnowledgeComponentId equals topic.Id
                             join model in db.KnowledgeModels.AsNoTracking() on topic.KnowledgeModelId equals model.Id
                             where ids.Contains(link.EvidenceEventId)
                             orderby topic.Name, topic.Id
                             select new { link.EvidenceEventId, Topic = new LessonHistoricalTopic(topic.Id, topic.Name, model.Code, model.Version) })
            .ToListAsync(token);
        var byEvent = targets.ToLookup(item => item.EvidenceEventId, item => item.Topic);
        return new(events.Take(DetailPageSize).Select(item => new LessonHistoricalEvidenceEvent(item.Id, item.SupersedesEvidenceEventId,
            item.Kind.ToString(), item.OccurredAtUtc, item.RecordedAtUtc, item.ReasonCode, item.PerformanceScore,
            byEvent[item.Id].ToArray())).ToArray(), events.Count > DetailPageSize);
    }

    private async Task<LiveSummaryPage<LessonHistoricalTopic>> ReadHistoricalTopicsAsync(Guid teacherId, Guid sessionId, int page,
        CancellationToken token)
    {
        var links = KnowledgeReferences().Where(item => item.SessionId == sessionId);
        var evidenceTargets = from source in HistoryManifest(teacherId, sessionId)
                              join root in db.EvidenceEvents.AsNoTracking() on source.Entry.EvidenceRootId equals (Guid?)root.Id
                              join entry in db.EvidenceEvents.AsNoTracking() on new { root.StudentId, root.SourceKind, root.SourceId }
                                  equals new { entry.StudentId, entry.SourceKind, entry.SourceId }
                              join target in db.EvidenceEventKnowledgeComponents.AsNoTracking() on entry.Id equals target.EvidenceEventId
                              where source.Visible && root.Kind == EvidenceEventKind.Observation && root.SourceKind == LessonEvidenceSource
                                  && root.SourceId == source.Attempt.Id && root.StudentId == source.Attempt.StudentId
                              select target.KnowledgeComponentId;
        var rows = await (from topic in db.KnowledgeComponents.AsNoTracking()
                          join model in db.KnowledgeModels.AsNoTracking() on topic.KnowledgeModelId equals model.Id
                          where links.Any(item => item.ComponentId == topic.Id) || evidenceTargets.Contains(topic.Id)
                          orderby topic.Name, model.Code, model.Version, topic.Id
                          select new LessonHistoricalTopic(topic.Id, topic.Name, model.Code, model.Version))
            .Skip(DetailOffset(page)).Take(DetailPageSize + 1).ToListAsync(token);
        return DetailPage(rows);
    }

    private sealed class ManifestSource
    {
        public required LessonClosureDisposition Entry { get; init; }
        public required StudentAttempt Attempt { get; init; }
        public required string Name { get; init; }
        public required LessonSessionActivity Activity { get; init; }
        public bool Visible { get; init; }
    }
}
