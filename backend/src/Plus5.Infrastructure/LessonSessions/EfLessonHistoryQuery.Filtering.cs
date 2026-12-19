using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonHistoryQuery
{
    private IQueryable<HistoryCandidate> ApplyFilters(IQueryable<HistoryCandidate> query, Guid teacherId, LessonHistoryFilter filter)
    {
        var students = db.Students.AsNoTracking().Where(item => item.TeacherAccountId == teacherId);
        var groups = db.Groups.AsNoTracking().Where(item => item.TeacherAccountId == teacherId);
        var participants = db.LessonSessionParticipants.AsNoTracking().Where(item => item.TeacherAccountId == teacherId);
        var materials = UsedMaterials();
        var topics = KnowledgeReferences();

        if (filter.StudentId is { } student)
            query = query.Where(row => participants.Any(item => item.LessonSessionId == row.Session.Id && item.StudentId == student));
        if (filter.GroupId is { } group)
            query = query.Where(row => row.Session.GroupId == group);
        if (filter.From is { } fromDay)
        {
            var from = LessonHistoryScope.ToUtc(fromDay);
            query = query.Where(row => row.Session.StartedAtUtc >= from);
        }
        if (filter.Through is { } throughDay)
        {
            var until = LessonHistoryScope.ToUtc(throughDay.AddDays(1));
            query = query.Where(row => row.Session.StartedAtUtc < until);
        }
        if (filter.Status is { } statusValue)
        {
            var status = Enum.Parse<LessonSessionStatus>(statusValue);
            query = query.Where(row => row.Session.Status == status);
        }
        if (filter.GoalOutcome is { } outcomeValue)
        {
            var outcome = Enum.Parse<LessonGoalOutcome>(outcomeValue);
            query = query.Where(row => row.Closure.GoalOutcome == outcome);
        }
        if (filter.Kind is { } kind)
        {
            var groupLesson = kind == "Group";
            query = query.Where(row => row.Session.GroupId.HasValue == groupLesson);
        }
        if (filter.ProgramId is { } program)
            query = query.Where(row => materials.Any(item => item.SessionId == row.Session.Id && item.Version.ProgramId == program));
        if (filter.SchoolGradeId is { } grade)
            query = query.Where(row => materials.Any(item => item.SessionId == row.Session.Id && item.Version.SchoolGradeId == grade));
        if (filter.MaterialVersionId is { } material)
            query = query.Where(row => materials.Any(item => item.SessionId == row.Session.Id && item.Version.Id == material));
        if (filter.KnowledgeComponentId is { } component)
            query = query.Where(row => topics.Any(item => item.SessionId == row.Session.Id && item.ComponentId == component));
        if (filter.HasDifficulty is { } difficulty)
            query = query.Where(row => (row.Closure.ObservedDifficulties != null) == difficulty);
        if (filter.HasHomeworkSuggestion is { } homework)
            query = query.Where(row => (row.Closure.HomeworkSuggestionText != null) == homework);
        if (filter.HasFollowUp is { } followUp)
            query = query.Where(row => (row.Closure.FollowUpText != null) == followUp);
        if (filter.Search is { } search)
            query = query.Where(row => row.Goal.Contains(search)
                || groups.Any(item => item.Id == row.Session.GroupId && item.Name.Contains(search))
                || participants.Any(item => item.LessonSessionId == row.Session.Id
                    && (!filter.StudentId.HasValue || item.StudentId == filter.StudentId)
                    && students.Any(student => student.Id == item.StudentId
                        && (student.FirstName + " " + student.LastName).Contains(search)))
                || materials.Any(item => item.SessionId == row.Session.Id && item.Version.Title.Contains(search))
                || topics.Any(item => item.SessionId == row.Session.Id && db.KnowledgeComponents.Any(topic =>
                    topic.Id == item.ComponentId && topic.Name.Contains(search))));
        return query;
    }

    private Task<List<PageRow>> ReadPageAsync(IQueryable<HistoryCandidate> query, bool oldestFirst,
        LessonHistoryScope.Cursor? cursor, int size, CancellationToken token)
    {
        if (cursor is not null)
        {
            query = oldestFirst
                ? query.Where(row => row.Session.StartedAtUtc > cursor.StartedAtUtc ||
                    (row.Session.StartedAtUtc == cursor.StartedAtUtc && row.Session.Id.CompareTo(cursor.Id) > 0))
                : query.Where(row => row.Session.StartedAtUtc < cursor.StartedAtUtc ||
                    (row.Session.StartedAtUtc == cursor.StartedAtUtc && row.Session.Id.CompareTo(cursor.Id) < 0));
        }

        var ordered = oldestFirst ? query.OrderBy(row => row.Session.StartedAtUtc).ThenBy(row => row.Session.Id)
            : query.OrderByDescending(row => row.Session.StartedAtUtc).ThenByDescending(row => row.Session.Id);
        var materials = UsedMaterials();
        var topics = KnowledgeReferences();

        return ordered.Take(size + 1).Select(row => new PageRow(row.Session.Id, row.Session.LessonPlanVersionId, row.Goal,
            row.Session.GroupId.HasValue
                ? db.Groups.Where(item => item.Id == row.Session.GroupId && item.TeacherAccountId == row.Session.TeacherAccountId)
                    .Select(item => item.Name).FirstOrDefault()
                : db.Students.Where(item => item.Id == row.Session.StudentId && item.TeacherAccountId == row.Session.TeacherAccountId)
                    .Select(item => item.FirstName + " " + item.LastName).FirstOrDefault(),
            row.Session.GroupId.HasValue,
            db.KnowledgeComponents.Where(topic => topics.Any(item => item.SessionId == row.Session.Id && item.ComponentId == topic.Id))
                .OrderBy(topic => topic.Name).ThenBy(topic => topic.Id).Select(topic => topic.Name).FirstOrDefault(),
            (from item in materials
             join program in db.Programs on item.Version.ProgramId equals (Guid?)program.Id
             where item.SessionId == row.Session.Id
             orderby item.Start, item.UsageId
             select program.Name).FirstOrDefault(),
            (from item in materials
             join grade in db.SchoolGrades on item.Version.SchoolGradeId equals (Guid?)grade.Id
             where item.SessionId == row.Session.Id
             orderby item.Start, item.UsageId
             select grade.Name).FirstOrDefault(),
            row.Session.Status, row.Closure.GoalOutcome, row.Session.StartedAtUtc, row.Session.CompletedAtUtc!.Value,
            row.Session.ScheduledStartsAtUtc, row.Session.ScheduledEndsAtUtc, row.Session.ScheduledTimeZoneId)).ToListAsync(token);
    }

    private IQueryable<UsedMaterial> UsedMaterials() =>
        from usage in db.LessonSessionActivityMaterialUsages.AsNoTracking()
        join version in db.MaterialVersions.AsNoTracking() on usage.MaterialVersionId equals version.Id
        select new UsedMaterial { SessionId = usage.LessonSessionId, UsageId = usage.Id, Start = usage.StartedAtUtc, Version = version };

    private IQueryable<KnowledgeReference> KnowledgeReferences() =>
        (from session in db.LessonSessions.AsNoTracking()
         join link in db.LessonPlanVersionKnowledgeComponents.AsNoTracking() on session.LessonPlanVersionId equals link.LessonPlanVersionId
         select new KnowledgeReference { SessionId = session.Id, ComponentId = link.KnowledgeComponentId })
        .Concat(from activity in db.LessonSessionActivities.AsNoTracking()
                join link in db.LessonActivityKnowledgeComponents.AsNoTracking() on activity.SourceLessonActivityId equals (Guid?)link.LessonActivityId
                select new KnowledgeReference { SessionId = activity.LessonSessionId, ComponentId = link.KnowledgeComponentId })
        .Concat(from usage in db.LessonSessionActivityMaterialUsages.AsNoTracking()
                join link in db.MaterialVersionKnowledgeComponents.AsNoTracking() on usage.MaterialVersionId equals link.MaterialVersionId
                select new KnowledgeReference { SessionId = usage.LessonSessionId, ComponentId = link.KnowledgeComponentId })
        .Concat(from attempt in db.StudentAttempts.AsNoTracking()
                join link in db.AssessableTaskVersionKnowledgeComponents.AsNoTracking() on attempt.AssessableTaskVersionId equals link.AssessableTaskVersionId
                select new KnowledgeReference { SessionId = attempt.LessonSessionId, ComponentId = link.KnowledgeComponentId });

    private sealed class UsedMaterial
    {
        public Guid SessionId { get; init; }
        public Guid UsageId { get; init; }
        public DateTimeOffset Start { get; init; }
        public required MaterialVersion Version { get; init; }
    }

    private sealed class KnowledgeReference
    {
        public Guid SessionId { get; init; }
        public Guid ComponentId { get; init; }
    }
}
