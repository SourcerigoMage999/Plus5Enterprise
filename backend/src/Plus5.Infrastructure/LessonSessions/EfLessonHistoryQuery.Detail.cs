using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonHistoryQuery
{
    public async Task<LessonHistoryResult<LessonHistoryDetail>> ReadDetailAsync(Guid teacherId, Guid sessionId,
        LessonHistoryFilter filter, LessonHistoryDetailScope scope, CancellationToken token)
    {
        var summaryScope = new LiveLessonSummaryScope(scope.ActivityId, ActivityPage: scope.ActivityPage,
            ParticipantPage: scope.ParticipantPage, HistoryPage: scope.HistoryPage);
        if (!LessonHistoryScope.IsValid(filter) || filter.Cursor is not null || !summaryScope.IsValid()
            || scope.ActivityId == Guid.Empty || scope.EvidenceAttemptId == Guid.Empty || !ValidHistoryPage(scope.ManifestPage)
            || !ValidHistoryPage(scope.TopicPage) || !ValidHistoryPage(scope.EvidencePage)
            || (scope.EvidencePage != 1 && !scope.EvidenceAttemptId.HasValue)) return new(LessonHistoryFailure.Invalid);

        var search = filter.Search?.Trim();
        filter = filter with { Search = string.IsNullOrEmpty(search) ? null : search };
        var owned = Candidates(teacherId);
        try
        {
            if (!await owned.AnyAsync(row => row.Session.Id == sessionId, token)) return new(LessonHistoryFailure.NotFound);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var resource = $"LessonSessionMutation:{sessionId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock {resource}, 'Shared', 'Transaction', 3000;
                IF @result < 0 THROW 51504, 'Lesson history is temporarily busy.', 1;
                """, token);

            if ((filter.StudentId.HasValue || filter.GroupId.HasValue) && await ReadContextAsync(teacherId, filter, token) is null)
                return new(LessonHistoryFailure.NotFound);
            var filtered = ApplyFilters(owned, teacherId, filter);
            var record = await filtered.SingleOrDefaultAsync(row => row.Session.Id == sessionId, token);
            if (record is null || record.Session.CompletedAtUtc is not { } completed) return new(LessonHistoryFailure.NotFound);
            var summary = await new EfLiveLessonSummaryQuery(db, clock).ReadSnapshotAsync(
                owned.Where(row => row.Session.Id == sessionId).Select(row => row.Session), teacherId, sessionId, summaryScope, token);
            if (summary is null) return new(LessonHistoryFailure.NotFound);

            var session = record.Session;
            var manifest = await ReadManifestAsync(teacherId, sessionId, scope.ManifestPage, token);
            var lineage = scope.EvidenceAttemptId is { } attemptId
                ? await ReadLineageAsync(teacherId, sessionId, attemptId, scope.EvidencePage, token) : null;
            if (scope.EvidenceAttemptId.HasValue && lineage is null) return new(LessonHistoryFailure.NotFound);
            var topics = await ReadHistoricalTopicsAsync(teacherId, sessionId, scope.TopicPage, token);
            var audit = await ReadHistoryAuditAsync(teacherId, sessionId, token);
            var (previous, next) = await ReadNeighborsAsync(filtered, session, filter.OldestFirst == true, token);
            var name = await ReadContextAsync(teacherId, new(StudentId: session.StudentId, GroupId: session.GroupId), token);
            var dossierId = filter.StudentId ?? session.StudentId;
            dossierId = await db.Students.AsNoTracking().Where(student => student.Id == dossierId
                    && student.TeacherAccountId == teacherId && student.ArchivedAtUtc == null)
                .Select(student => (Guid?)student.Id).SingleOrDefaultAsync(token);
            var calendarStatus = await db.Sessions.AsNoTracking().Where(item => item.Id == session.CalendarSessionId
                    && item.TeacherAccountId == teacherId).Select(item => item.Status.ToString()).SingleOrDefaultAsync(token);
            var closure = record.Closure;
            var result = new LessonHistoryDetail(summary, name, dossierId, closure.GoalOutcome.ToString(), session.StartedAtUtc,
                completed, session.VoidedAtUtc, session.VoidReason, calendarStatus, session.ScheduledStartsAtUtc,
                session.ScheduledEndsAtUtc, session.ScheduledTimeZoneId, LessonHistoryScope.TimeZoneId,
                new(closure.ClosureSummary, closure.ObservedDifficulties, closure.HomeworkSuggestionText, closure.FollowUpText),
                audit, previous, next, scope, manifest, topics, lineage);
            await tx.CommitAsync(token);
            return new(LessonHistoryFailure.None, result);
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222 or 51504)
        {
            return new(LessonHistoryFailure.Busy);
        }
    }

    private static async Task<(Guid? Previous, Guid? Next)> ReadNeighborsAsync(IQueryable<HistoryCandidate> query,
        LessonSession session, bool oldestFirst, CancellationToken token)
    {
        var at = session.StartedAtUtc;
        var id = session.Id;
        var older = await query.Where(row => row.Session.StartedAtUtc < at
                || (row.Session.StartedAtUtc == at && row.Session.Id.CompareTo(id) < 0))
            .OrderByDescending(row => row.Session.StartedAtUtc).ThenByDescending(row => row.Session.Id)
            .Select(row => (Guid?)row.Session.Id).FirstOrDefaultAsync(token);
        var newer = await query.Where(row => row.Session.StartedAtUtc > at
                || (row.Session.StartedAtUtc == at && row.Session.Id.CompareTo(id) > 0))
            .OrderBy(row => row.Session.StartedAtUtc).ThenBy(row => row.Session.Id)
            .Select(row => (Guid?)row.Session.Id).FirstOrDefaultAsync(token);
        return oldestFirst ? (older, newer) : (newer, older);
    }

    private Task<List<LessonHistoricalAudit>> ReadHistoryAuditAsync(Guid teacherId, Guid sessionId, CancellationToken token) =>
        (from audit in db.LessonSessionAuditEvents.AsNoTracking()
         join operation in db.LessonSessionOperations.AsNoTracking() on new { audit.LessonSessionId, audit.OperationId }
            equals new { operation.LessonSessionId, operation.OperationId }
         where audit.LessonSessionId == sessionId && audit.TeacherAccountId == teacherId && operation.TeacherAccountId == teacherId
           && (audit.Action == "LESSON_COMPLETED" || audit.Action == "LESSON_VOIDED")
         orderby operation.AppliedRevision
         select new LessonHistoricalAudit(audit.Action, audit.OccurredAtUtc, operation.AppliedRevision)).Take(2).ToListAsync(token);

    private const int DetailPageSize = 25;
    private static bool ValidHistoryPage(int page) => page is >= 1 and <= 100_000;
    private static int DetailOffset(int page) => (page - 1) * DetailPageSize;
    private static LiveSummaryPage<T> DetailPage<T>(IReadOnlyList<T> rows) => new(rows.Take(DetailPageSize).ToArray(), rows.Count > DetailPageSize);
}
