using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLiveLessonSummaryQuery(Plus5DbContext db, TimeProvider clock) : ILiveLessonSummaryQuery
{
    public async Task<LiveLessonSummaryResult> ReadAsync(Guid teacherId, Guid sessionId, LiveLessonSummaryScope scope,
        CancellationToken cancellationToken)
    {
        if (!scope.IsValid()) return new(LiveLessonSummaryFailure.InvalidPage);
        var owned = db.LessonSessions.AsNoTracking().Where(item => item.Id == sessionId && item.TeacherAccountId == teacherId);

        try
        {
            if (!await owned.AnyAsync(cancellationToken)) return new(LiveLessonSummaryFailure.NotFound);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var resource = $"LessonSessionMutation:{sessionId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock {resource}, 'Shared', 'Transaction', 3000;
                IF @result < 0 THROW 51504, 'Lesson summary is temporarily busy.', 1;
                """, cancellationToken);
            var summary = await ReadSnapshotAsync(owned, teacherId, sessionId, scope, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return summary is null ? new(LiveLessonSummaryFailure.NotFound) : new(LiveLessonSummaryFailure.None, summary);
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222 or 51504)
        {
            return new(LiveLessonSummaryFailure.Busy);
        }
    }

    private async Task<LiveLessonSummary?> ReadSnapshotAsync(IQueryable<LessonSession> owned, Guid teacherId,
        Guid sessionId, LiveLessonSummaryScope scope, CancellationToken token)
    {
        var baseline = await (
            from candidate in owned
            join plan in db.LessonPlanVersions.AsNoTracking() on candidate.LessonPlanVersionId equals plan.Id
            select new { Session = candidate, plan.Goal, plan.VersionNumber, plan.TargetDurationMinutes })
            .SingleOrDefaultAsync(token);
        if (baseline is null) return null;

        var session = baseline.Session;
        var participants = from participant in db.LessonSessionParticipants.AsNoTracking()
                           join student in db.Students.AsNoTracking() on participant.StudentId equals student.Id
                           where participant.LessonSessionId == sessionId && participant.TeacherAccountId == teacherId
                               && student.TeacherAccountId == teacherId
                               && (!scope.ParticipantId.HasValue || participant.Id == scope.ParticipantId)
                           select new { participant.Id, participant.CapturedAtUtc, Name = student.FirstName + " " + student.LastName };
        var participantCount = await participants.CountAsync(token);
        if (scope.ParticipantId.HasValue && participantCount == 0) return null;

        // The Ready snapshot and runtime cap (200) bound this lesson-wide calculation.
        var timeline = await db.LessonSessionActivities.AsNoTracking().Where(item => item.LessonSessionId == sessionId)
            .OrderBy(item => item.SortOrder).ThenBy(item => item.Id)
            .Select(item => new ActivityRow(item.Id, item.SourceLessonActivityId, item.Name, item.Origin, item.Status,
                item.StatusReason, item.SortOrder, item.DurationMinutes, item.StartedAtUtc, item.PausedAtUtc, item.CompletedAtUtc))
            .ToListAsync(token);
        var selected = scope.ActivityId.HasValue ? timeline.SingleOrDefault(item => item.Id == scope.ActivityId) : null;
        if (scope.ActivityId.HasValue && selected is null) return null;

        var planActivities = await db.LessonActivities.AsNoTracking()
            .Where(item => item.LessonPlanVersionId == session.LessonPlanVersionId)
            .Select(item => new PlanActivity(item.Id, item.SortOrder, item.DurationMinutes))
            .ToDictionaryAsync(item => item.Id, token);
        var readAt = clock.GetUtcNow();
        var end = session.Status switch
        {
            LessonSessionStatus.InProgress => readAt,
            LessonSessionStatus.Completed => session.CompletedAtUtc,
            LessonSessionStatus.Voided => session.CompletedAtUtc ?? session.VoidedAtUtc,
            _ => null,
        };
        var transitions = TransitionRows(sessionId);
        var timing = await ReadTimingAsync(timeline, transitions, end, token);
        var activityViews = timeline.Where(item => selected is null || item.Id == selected.Id).Select(item =>
        {
            var plan = planActivities.GetValueOrDefault(item.SourceId ?? Guid.Empty);
            var measured = timing[item.Id];
            return new LiveSummaryActivity(item.Id, item.Name, item.Origin.ToString(), item.Status.ToString(),
                item.Reason, item.SortOrder, plan?.SortOrder, plan?.DurationMinutes,
                item.Origin == LessonSessionActivityOrigin.AdHoc ? item.DurationMinutes : null,
                measured.StartOrder, item.StartedAt, item.CompletedAt, measured.ActiveSeconds);
        });
        var activityPage = Page(activityViews.Skip(Offset(scope.ActivityPage)).Take(PageSize + 1).ToList());

        var attempts = db.StudentAttempts.AsNoTracking()
            .Where(item => item.LessonSessionId == sessionId
                && (!scope.ActivityId.HasValue || item.LessonSessionActivityId == scope.ActivityId)
                && participants.Any(person => person.Id == item.LessonSessionParticipantId));
        var submissions = await attempts.GroupBy(item => item.LessonSessionParticipantId)
            .Select(group => new { group.Key, Count = group.LongCount() }).ToDictionaryAsync(item => item.Key, item => item.Count, token);
        var accuracyRows = await ReadAccuracyAsync(sessionId, attempts, token);
        var rosterRows = await participants.OrderBy(item => item.CapturedAtUtc).ThenBy(item => item.Id)
            .Skip(Offset(scope.ParticipantPage)).Take(PageSize + 1).ToListAsync(token);
        var roster = Page(rosterRows.Select(item =>
        {
            var count = submissions.GetValueOrDefault(item.Id);
            return new LiveSummaryParticipant(item.Id, item.Name, count == 0 ? "NoSubmission" : "Submitted",
                count, Accuracy(accuracyRows[item.Id]));
        }).ToList());

        var history = selected is null ? null : await ReadHistoryAsync(selected, transitions, attempts, scope.HistoryPage, token);
        return new(session.Id, session.Status.ToString(), session.Revision, readAt, session.LessonPlanVersionId,
            baseline.VersionNumber, baseline.Goal, session.GroupId.HasValue, scope,
            BuildTime(session.StartedAtUtc, end, baseline.TargetDurationMinutes, planActivities, timeline, timing),
            Progress(timeline), new(participantCount, submissions.Count, participantCount - submissions.Count, submissions.Values.Sum()),
            Accuracy(accuracyRows.SelectMany(group => group)), activityPage, roster, history);
    }

    private async Task<ILookup<Guid, AccuracyRow>> ReadAccuracyAsync(Guid sessionId, IQueryable<StudentAttempt> attempts,
        CancellationToken token)
    {
        var lastAttempts = attempts.Where(item => !attempts.Any(later =>
            later.LessonSessionParticipantId == item.LessonSessionParticipantId
            && later.LessonSessionActivityId == item.LessonSessionActivityId && later.MaterialUsageId == item.MaterialUsageId
            && later.AssessableTaskVersionId == item.AssessableTaskVersionId && later.AttemptNumber > item.AttemptNumber));
        var corrections = db.StudentAttemptCorrections.AsNoTracking().Where(item => item.LessonSessionId == sessionId);
        var latestCorrections = corrections.Where(item => !corrections.Any(later => later.StudentAttemptId == item.StudentAttemptId
            && (later.CorrectedAtUtc > item.CorrectedAtUtc
                || (later.CorrectedAtUtc == item.CorrectedAtUtc && later.Id.CompareTo(item.Id) > 0))));
        var rows = await (
            from attempt in lastAttempts
            join activity in db.LessonSessionActivities.AsNoTracking() on attempt.LessonSessionActivityId equals activity.Id
            join correction in latestCorrections on attempt.Id equals correction.StudentAttemptId into applied
            from correction in applied.DefaultIfEmpty()
            let hidden = activity.FeedbackMode == LessonSessionFeedbackMode.Deferred && activity.FeedbackReleasedAtUtc == null
            group !hidden && (correction == null ? attempt.IsCorrect : correction.IsCorrect)
                by new { attempt.LessonSessionParticipantId, Hidden = hidden } into observations
            select new AccuracyRow(observations.Key.LessonSessionParticipantId, observations.Key.Hidden,
                observations.LongCount(), observations.LongCount(correct => correct)))
            .ToListAsync(token);
        return rows.ToLookup(item => item.ParticipantId);
    }

    private static LiveSummaryAccuracy Accuracy(IEnumerable<AccuracyRow> scope)
    {
        long evaluated = 0;
        long correct = 0;
        foreach (var row in scope)
        {
            if (row.Hidden) return new("HiddenPendingFeedback");
            evaluated += row.Observations;
            correct += row.Correct;
        }

        return evaluated == 0 ? new("NotAvailable") : new("Available", evaluated, correct, Percent(correct, evaluated));
    }

    private static LiveSummaryProgress Progress(IReadOnlyCollection<ActivityRow> timeline)
    {
        var planned = Count(timeline.Where(item => item.Origin == LessonSessionActivityOrigin.Planned));
        var adHoc = Count(timeline.Where(item => item.Origin == LessonSessionActivityOrigin.AdHoc));
        return new(planned, adHoc, Percent(planned.Completed + adHoc.Completed, timeline.Count),
            Percent(planned.Completed, planned.Total));
    }

    private static LiveSummaryStatusCounts Count(IEnumerable<ActivityRow> activities)
    {
        var counts = activities.ToLookup(item => item.Status);
        return new(counts[LessonSessionActivityStatus.Pending].Count(), counts[LessonSessionActivityStatus.InProgress].Count(),
            counts[LessonSessionActivityStatus.Paused].Count(), counts[LessonSessionActivityStatus.Completed].Count(),
            counts[LessonSessionActivityStatus.Partial].Count(), counts[LessonSessionActivityStatus.Skipped].Count());
    }

    private static decimal? Percent(long count, long total) => total == 0 ? null : 100m * count / total;
    private const int PageSize = LiveLessonSummaryScope.PageSize;
    private static int Offset(int page) => (page - 1) * PageSize;
    private static LiveSummaryPage<T> Page<T>(List<T> rows) => new(rows.Take(PageSize).ToArray(), rows.Count > PageSize);

    private sealed record ActivityRow(Guid Id, Guid? SourceId, string Name, LessonSessionActivityOrigin Origin,
        LessonSessionActivityStatus Status, string? Reason, int SortOrder, int DurationMinutes,
        DateTimeOffset? StartedAt, DateTimeOffset? PausedAt, DateTimeOffset? CompletedAt);
    private sealed record PlanActivity(Guid Id, int SortOrder, int DurationMinutes);
    private sealed record AccuracyRow(Guid ParticipantId, bool Hidden, long Observations, long Correct);
}
