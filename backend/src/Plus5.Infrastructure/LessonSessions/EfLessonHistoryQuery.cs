using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonHistoryQuery(Plus5DbContext db, TimeProvider clock) : ILessonHistoryQuery, ILessonHistoryDetailQuery
{
    public async Task<LessonHistoryResult<LessonHistoryPage>> ReadAsync(Guid teacherId, LessonHistoryFilter filter, CancellationToken token)
    {
        if (!LessonHistoryScope.IsValid(filter)) return new(LessonHistoryFailure.Invalid);
        var term = filter.Search?.Trim();
        filter = filter with { Search = string.IsNullOrEmpty(term) ? null : term, OldestFirst = filter.OldestFirst == true,
            PageSize = filter.PageSize ?? 25 };
        var fingerprint = LessonHistoryScope.Fingerprint(teacherId, filter);
        var cursor = filter.Cursor is null ? null : LessonHistoryScope.Cursor.Decode(filter.Cursor, fingerprint);
        if (filter.Cursor is not null && cursor is null) return new(LessonHistoryFailure.Invalid);

        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            var contextName = await ReadContextAsync(teacherId, filter, token);
            if ((filter.StudentId.HasValue || filter.GroupId.HasValue) && contextName is null)
                return new(LessonHistoryFailure.NotFound);

            var filtered = ApplyFilters(Candidates(teacherId), teacherId, filter);
            var total = await filtered.CountAsync(token);
            var overview = await ReadOverviewAsync(filtered, token);
            var size = filter.PageSize!.Value;
            var page = await ReadPageAsync(filtered, filter.OldestFirst == true, cursor, size, token);
            var rows = page.Take(size).ToArray();
            var accuracy = await ReadAccuracyAsync(rows, teacherId, filter.StudentId, token);
            var response = rows.Select(row => new LessonHistoryRow(row.Id, row.Goal, row.PlanVersionId, row.Name, row.IsGroup,
                row.Topic, row.Program, row.Grade, row.Status.ToString(), row.Outcome.ToString(), row.Start, row.End,
                (long)(row.End - row.Start).TotalSeconds, row.ScheduledStart, row.ScheduledEnd, row.ScheduledZone,
                row.Status == LessonSessionStatus.Voided ? new("NotApplicable") : LessonOperationalAccuracy.Summarize(accuracy[row.Id]),
                filter.StudentId.HasValue)).ToArray();
            var last = rows.LastOrDefault();
            var next = page.Count > size && last is not null
                ? new LessonHistoryScope.Cursor(last.Start, last.Id, fingerprint).Encode() : null;
            await tx.CommitAsync(token);
            return new(LessonHistoryFailure.None, new(response, total, next, contextName, LessonHistoryScope.TimeZoneId, overview));
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222)
        {
            return new(LessonHistoryFailure.Busy);
        }
    }

    private IQueryable<HistoryCandidate> Candidates(Guid teacherId) =>
        from session in db.LessonSessions.AsNoTracking()
        join closure in db.LessonClosures.AsNoTracking() on session.Id equals closure.LessonSessionId
        join plan in db.LessonPlanVersions.AsNoTracking() on session.LessonPlanVersionId equals plan.Id
        where session.TeacherAccountId == teacherId && session.CompletedAtUtc.HasValue
            && (session.Status == LessonSessionStatus.Completed || session.Status == LessonSessionStatus.Voided)
        select new HistoryCandidate { Session = session, Closure = closure, Goal = plan.Goal };

    private async Task<string?> ReadContextAsync(Guid teacherId, LessonHistoryFilter filter, CancellationToken token)
    {
        if (filter.StudentId is { } studentId)
            return await db.Students.AsNoTracking().Where(item => item.TeacherAccountId == teacherId && item.Id == studentId)
                .Select(item => item.FirstName + " " + item.LastName).SingleOrDefaultAsync(token);
        if (filter.GroupId is { } groupId)
            return await db.Groups.AsNoTracking().Where(item => item.TeacherAccountId == teacherId && item.Id == groupId)
                .Select(item => item.Name).SingleOrDefaultAsync(token);
        return null;
    }

    private async Task<LessonHistoryOverview> ReadOverviewAsync(IQueryable<HistoryCandidate> source, CancellationToken token)
    {
        var end = LessonHistoryScope.Today(clock.GetUtcNow());
        var start = end.AddDays(-6);
        var from = LessonHistoryScope.ToUtc(start);
        var until = LessonHistoryScope.ToUtc(end.AddDays(1));
        var totals = await source.Where(row => row.Session.Status == LessonSessionStatus.Completed
                && row.Session.StartedAtUtc >= from && row.Session.StartedAtUtc < until)
            .GroupBy(_ => 1)
            .Select(rows => new
            {
                Count = rows.Count(),
                Achieved = rows.Count(row => row.Closure.GoalOutcome == LessonGoalOutcome.Achieved),
                Partial = rows.Count(row => row.Closure.GoalOutcome == LessonGoalOutcome.PartiallyAchieved),
                NotAchieved = rows.Count(row => row.Closure.GoalOutcome == LessonGoalOutcome.NotAchieved),
                Insufficient = rows.Count(row => row.Closure.GoalOutcome == LessonGoalOutcome.InsufficientlyAssessed),
                Average = rows.Average(row => (double)EF.Functions.DateDiffSecond(row.Session.StartedAtUtc, row.Session.CompletedAtUtc!.Value)),
            }).SingleOrDefaultAsync(token);
        return new(start, end, totals?.Count ?? 0, totals?.Achieved ?? 0, totals?.Partial ?? 0,
            totals?.NotAchieved ?? 0, totals?.Insufficient ?? 0, totals?.Average);
    }

    private async Task<ILookup<Guid, LessonOperationalAccuracy.AccuracyCount>> ReadAccuracyAsync(IReadOnlyCollection<PageRow> rows,
        Guid teacherId, Guid? studentId, CancellationToken token)
    {
        var ids = rows.Where(row => row.Status == LessonSessionStatus.Completed).Select(row => row.Id).ToArray();
        if (ids.Length == 0) return Array.Empty<LessonOperationalAccuracy.AccuracyCount>().ToLookup(row => row.SessionId);
        var attempts = db.StudentAttempts.AsNoTracking().Where(item => ids.Contains(item.LessonSessionId)
            && db.LessonSessionParticipants.Any(person => person.Id == item.LessonSessionParticipantId
                && person.TeacherAccountId == teacherId && person.LessonSessionId == item.LessonSessionId
                && (!studentId.HasValue || person.StudentId == studentId)));
        var corrections = db.StudentAttemptCorrections.AsNoTracking().Where(item => ids.Contains(item.LessonSessionId));
        return (await LessonOperationalAccuracy.Count(db, attempts, corrections).ToListAsync(token)).ToLookup(row => row.SessionId);
    }

    private sealed class HistoryCandidate
    {
        public required LessonSession Session { get; init; }
        public required LessonClosure Closure { get; init; }
        public required string Goal { get; init; }
    }

    private sealed record PageRow(Guid Id, Guid PlanVersionId, string Goal, string? Name, bool IsGroup,
        string? Topic, string? Program, string? Grade, LessonSessionStatus Status, LessonGoalOutcome Outcome,
        DateTimeOffset Start, DateTimeOffset End, DateTimeOffset? ScheduledStart, DateTimeOffset? ScheduledEnd, string? ScheduledZone);
}
