using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Homework;
using Plus5.Domain.Homework;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.Homework;

public sealed class EfHomeworkOverviewQuery(Plus5DbContext db, TimeProvider clock) : IHomeworkOverviewQuery
{
    private IQueryable<HomeworkAssignment> Owned(Guid owner) =>
        db.Set<HomeworkAssignment>().AsNoTracking().Where(a => a.TeacherAccountId == owner);

    private IQueryable<HomeworkOption> Options(Guid owner, string kind)
    {
        var owned = Owned(owner);
        if (kind == "Group")
            return db.Groups.AsNoTracking().Where(g => g.TeacherAccountId == owner && owned.Any(a => a.GroupId == g.Id))
                .Select(g => new HomeworkOption { Id = g.Id, Label = g.Name });

        return db.Students.AsNoTracking().Where(s => s.TeacherAccountId == owner &&
            owned.Any(a => a.Recipients.Any(r => r.StudentId == s.Id)))
            .Select(s => new HomeworkOption { Id = s.Id, Label = s.FirstName + " " + s.LastName });
    }

    public async Task<HomeworkResult<IReadOnlyList<HomeworkOption>>> OptionsAsync(Guid teacherId, string kind,
        string? search, Guid? selectedId, CancellationToken token)
    {
        if (kind is not ("Student" or "Group") || search?.Length > 120 || selectedId == Guid.Empty)
            return new(HomeworkFailure.Invalid);
        var options = Options(teacherId, kind);
        if (selectedId.HasValue) options = options.Where(o => o.Id == selectedId);
        else if (!string.IsNullOrWhiteSpace(search)) options = options.Where(o => o.Label.Contains(search.Trim()));
        var rows = await options.OrderBy(o => o.Label).ThenBy(o => o.Id).Take(25).ToListAsync(token);
        return selectedId.HasValue && rows.Count == 0 ? new(HomeworkFailure.Missing) : new(HomeworkFailure.None, rows);
    }

    private static bool Valid(HomeworkFilter f) => f.Search?.Length is not > 120 && f.PageSize is >= 1 and <= 50
        && f.StudentId != Guid.Empty && f.GroupId != Guid.Empty && f.Cursor?.Length is not > 512
        && f.From is not { Year: < 2 } && f.Through is not { Year: 9999 } && !(f.From > f.Through)
        && f.Due is null or "None" or "Upcoming" or "Past" && f.Sort is "Newest" or "Due"
        && f.Source is null or "Manual" or "Lesson"
        && f.Tab is "All" or "Active" or "Waiting" or "Reviewed" or "Overdue" or "Draft";

    private IQueryable<HomeworkAssignment> Filtered(Guid owner, HomeworkFilter f, DateTimeOffset now)
    {
        var rows = Owned(owner);
        if (f.Search != null) rows = rows.Where(a => a.Title.Contains(f.Search));
        if (f.GroupId.HasValue) rows = rows.Where(a => a.GroupId == f.GroupId);
        if (f.StudentId.HasValue) rows = rows.Where(a => a.Recipients.Any(r => r.StudentId == f.StudentId));
        if (f.Source != null) rows = rows.Where(a => (a.SourceLessonSessionId != null) == (f.Source == "Lesson"));
        if (f.From is { } first)
        {
            var start = LessonHistoryScope.ToUtc(first);
            rows = rows.Where(a => a.AssignedAtUtc >= start);
        }
        if (f.Through is { } last)
        {
            var end = LessonHistoryScope.ToUtc(last.AddDays(1));
            rows = rows.Where(a => a.AssignedAtUtc < end);
        }
        var limit = now.AddHours(168);
        return f.Due switch
        {
            "None" => rows.Where(a => a.DueAtUtc == null),
            "Upcoming" => rows.Where(a => a.DueAtUtc >= now && a.DueAtUtc < limit),
            "Past" => rows.Where(a => a.DueAtUtc < now),
            _ => rows,
        };
    }

    public async Task<HomeworkResult<HomeworkOverview>> ReadAsync(Guid teacherId, HomeworkFilter filter, CancellationToken token)
    {
        var f = filter with { PageSize = filter.PageSize ?? 25, Sort = filter.Sort ?? "Newest", Tab = filter.Tab ?? "All",
            Search = string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim() };
        if (!Valid(f)) return new(HomeworkFailure.Invalid);
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { teacherId, Filter = f with { Cursor = null } })));
        var cursor = f.Cursor == null ? null : Decode(f.Cursor, fingerprint);
        if (f.Cursor != null && cursor == null) return new(HomeworkFailure.Invalid);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        if (f.StudentId.HasValue && !await db.Students.AnyAsync(s => s.TeacherAccountId == teacherId && s.Id == f.StudentId, token)
            || f.GroupId.HasValue && !await db.Groups.AnyAsync(g => g.TeacherAccountId == teacherId && g.Id == f.GroupId, token))
            return new(HomeworkFailure.Missing);

        var now = clock.GetUtcNow();
        var end = now.AddHours(168);
        var nearest = f.Sort == "Due";
        var rows = from a in Filtered(teacherId, f, now)
                   let recipients = a.Recipients.Where(r => !f.StudentId.HasValue || r.StudentId == f.StudentId)
                   let submitted = recipients.Where(r => r.Submission != null && r.Submission.SubmittedAtUtc != null)
                   let waiting = submitted.Count(r => r.Submission!.ReviewedAtUtc == null)
                   let missing = recipients.Count(r => r.Submission == null || r.Submission.SubmittedAtUtc == null)
                   let active = a.Status == HomeworkStatus.Active
                   let reviewable = active || a.Status == HomeworkStatus.Closed
                   let overdue = active && a.DueAtUtc < now && missing > 0
                   where f.Tab == "All" || (f.Tab == "Active" && active) ||
                       (f.Tab == "Draft" && a.Status == HomeworkStatus.Draft) ||
                       (f.Tab == "Waiting" && reviewable && waiting > 0) ||
                       (f.Tab == "Reviewed" && reviewable && submitted.Any() && waiting == 0) ||
                       (f.Tab == "Overdue" && overdue)
                   select new
                   {
                       a.Id, a.Status, a.Title, a.AssignedAtUtc, a.DueAtUtc, a.GroupId, a.SourceLessonSessionId,
                       Key = nearest ? a.DueAtUtc ?? DateTimeOffset.MaxValue : a.AssignedAtUtc ?? a.CreatedAtUtc,
                       Total = recipients.Count(), Submitted = submitted.Count(), Waiting = waiting,
                       Missing = active ? missing : 0, Overdue = overdue,
                       Upcoming = active && a.DueAtUtc >= now && a.DueAtUtc < end,
                       Late = submitted.Count(r => r.Submission!.SubmittedAtUtc > a.DueAtUtc),
                   };
        var totals = await rows.GroupBy(r => r.Status).Select(g => new
        {
            State = g.Key, Count = g.Count(), Submitted = g.Sum(r => r.Submitted), Waiting = g.Sum(r => r.Waiting),
            Missing = g.Sum(r => r.Missing), Overdue = g.Count(r => r.Overdue), Upcoming = g.Count(r => r.Upcoming),
        }).ToListAsync(token);
        if (cursor != null)
            rows = rows.Where(r => (nearest ? r.Key > cursor.At : r.Key < cursor.At)
                || (r.Key == cursor.At && r.Id.CompareTo(cursor.Id) > 0));

        var size = f.PageSize.Value;
        var ordered = nearest ? rows.OrderBy(r => r.Key) : rows.OrderByDescending(r => r.Key);
        var page = await ordered.ThenBy(r => r.Id).Take(size + 1).Select(r => new
        {
            Row = r,
            Group = db.Groups.Where(g => g.TeacherAccountId == teacherId && g.Id == r.GroupId).Select(g => g.Name).SingleOrDefault(),
            Student = db.Students.Where(s => s.TeacherAccountId == teacherId && (f.StudentId == s.Id ||
                (r.GroupId == null && f.StudentId == null && db.Set<HomeworkAssignmentRecipient>().Any(rec =>
                    rec.TeacherAccountId == teacherId && rec.AssignmentId == r.Id && rec.StudentId == s.Id))))
                .Select(s => s.FirstName + " " + s.LastName).FirstOrDefault(),
            Voided = db.LessonSessions.Any(s => s.TeacherAccountId == teacherId && s.Id == r.SourceLessonSessionId
                && s.Status == LessonSessionStatus.Voided),
        }).ToListAsync(token);
        await tx.CommitAsync(token);

        var results = page.Take(size).Select(item =>
        {
            var r = item.Row;
            var context = item.Group == null ? item.Student ?? "Pojedinačno" :
                item.Student == null ? item.Group + " · grupa" : item.Student + " · " + item.Group;
            return new HomeworkRow(r.Id, r.Title, r.Status.ToString(), context, r.SourceLessonSessionId != null,
                item.Voided, r.AssignedAtUtc, r.DueAtUtc, r.Total, r.Submitted, r.Waiting, r.Late, r.Overdue);
        }).ToArray();
        var work = totals.Where(t => t.State is HomeworkStatus.Active or HomeworkStatus.Closed).ToArray();
        var last = page.Count > size ? page[size - 1].Row : null;
        var next = last == null ? null : Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(new Cursor(last.Key, last.Id, fingerprint)));
        return new(HomeworkFailure.None, new(results, totals.Sum(t => t.Count), work.Sum(t => t.Submitted),
            work.Sum(t => t.Waiting), work.Sum(t => t.Missing), work.Sum(t => t.Overdue), work.Sum(t => t.Upcoming), next));
    }

    private sealed record Cursor(DateTimeOffset At, Guid Id, string Fingerprint);

    private static Cursor? Decode(string cursor, string fingerprint)
    {
        try
        {
            var key = JsonSerializer.Deserialize<Cursor>(Convert.FromBase64String(cursor));
            return key is { At.Offset.Ticks: 0 } && key.Id != Guid.Empty && key.Fingerprint == fingerprint ? key : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException) { return null; }
    }
}
