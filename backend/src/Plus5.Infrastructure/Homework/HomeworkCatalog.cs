using Microsoft.EntityFrameworkCore;
using Plus5.Application.Homework;
using Plus5.Domain.Groups;
using Plus5.Domain.Homework;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Domain.Students;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.Homework;

internal sealed class HomeworkCatalog(Plus5DbContext db, Guid owner, DateTimeOffset now)
{
    internal const int StudentLimit = 500;
    private const int Page = 40;

    private IQueryable<Student> Students => db.Students.AsNoTracking().Where(s => s.TeacherAccountId == owner);
    private IQueryable<Group> Groups => db.Groups.AsNoTracking().Where(g => g.TeacherAccountId == owner);
    private IQueryable<LessonSession> Sessions => db.LessonSessions.AsNoTracking().Where(s => s.TeacherAccountId == owner);

    internal Task<string?> GroupAsync(Guid? groupId, bool activeOnly, CancellationToken token) =>
        groupId.HasValue ? Groups.Where(g => g.Id == groupId && (!activeOnly ||
            (g.Status == GroupStatus.Active && g.ArchivedAtUtc == null))).Select(g => g.Name).SingleOrDefaultAsync(token)
            : Task.FromResult<string?>(null);

    internal Task<HomeworkSource?> SourceAsync(Guid? sessionId, CancellationToken token) =>
        sessionId.HasValue ? (from session in Sessions
                              join closure in db.LessonClosures on session.Id equals closure.LessonSessionId
                              where session.Id == sessionId && session.Status != LessonSessionStatus.InProgress
                              select new HomeworkSource(closure.HomeworkSuggestionText,
                                  session.Status == LessonSessionStatus.Voided, session.Revision)).SingleOrDefaultAsync(token)
            : Task.FromResult<HomeworkSource?>(null);

    private IQueryable<Student> Eligible(Guid? group, Guid? session)
    {
        var students = Students.Where(s => s.Status == StudentStatus.Active && s.ArchivedAtUtc == null);
        if (group.HasValue)
            students = students.Where(s => db.GroupMemberships.Any(m => m.TeacherAccountId == owner &&
                m.GroupId == group && m.StudentId == s.Id && m.JoinedAtUtc <= now &&
                (m.LeftAtUtc == null || m.LeftAtUtc > now)));
        if (session.HasValue)
            students = students.Where(s => db.LessonSessionParticipants.Any(p => p.TeacherAccountId == owner &&
                p.LessonSessionId == session && p.StudentId == s.Id));
        return students;
    }

    private static IQueryable<HomeworkChoice> Names(IQueryable<Student> students) =>
        students.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Id)
            .Select(s => new HomeworkChoice(s.Id, s.FirstName + " " + s.LastName));

    internal Task<List<HomeworkChoice>> RecipientsAsync(Guid[] ids, CancellationToken token) =>
        Names(Students.Where(s => ids.Contains(s.Id))).Take(StudentLimit + 1).ToListAsync(token);

    internal async Task<(List<HomeworkChoice> Students, Guid[] Members)> SelectionAsync(HomeworkDraft draft, CancellationToken token)
    {
        var ids = draft.Recipients ?? [];
        var students = await Names(Eligible(draft.GroupId, draft.SourceLessonSessionId).Where(s => ids.Contains(s.Id)))
            .Take(StudentLimit + 1).ToListAsync(token);
        var members = draft.GroupId.HasValue
            ? await db.GroupMemberships.Where(m => m.TeacherAccountId == owner && m.GroupId == draft.GroupId
                && m.JoinedAtUtc <= now && (m.LeftAtUtc == null || m.LeftAtUtc > now))
                .OrderBy(m => m.Id).Select(m => m.Id).Take(StudentLimit + 1).ToArrayAsync(token)
            : [];
        return (students, members);
    }

    private IQueryable<MaterialVersion> Available =>
        from m in db.Materials.AsNoTracking()
        join v in db.MaterialVersions on m.Id equals v.MaterialId
        where m.OwnerTeacherId == owner && m.Status == MaterialStatus.Active && m.ArchivedAtUtc == null
            && m.CurrentVersionId == v.Id && v.Status == MaterialVersionStatus.Active
            && db.MaterialFiles.Any(f => f.MaterialVersionId == v.Id && f.Status == MaterialFileStatus.Clean)
        select v;

    internal async Task<List<HomeworkVersion>> VersionsAsync(Guid[] versions, Guid[] tasks, CancellationToken token)
    {
        var rows = await Available.Where(v => versions.Contains(v.Id)).Select(v =>
            new { v.Id, v.Title, v.VersionNumber }).ToListAsync(token);
        var items = rows.Select(v => new HomeworkVersion(v.Id, null, $"{v.Title} · v{v.VersionNumber}", null, null, [])).ToList();
        if (tasks.Length == 0) return items;

        var confirmed = await db.AssessableTaskVersions.AsNoTracking().Where(t => tasks.Contains(t.Id)
            && versions.Contains(t.MaterialVersionId) && Available.Any(v => v.Id == t.MaterialVersionId && v.MaterialId == t.MaterialId))
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .Select(t => new { t.Id, t.MaterialVersionId, t.Prompt, t.TaskTypeCode, t.VersionNumber,
                Components = (from map in db.AssessableTaskVersionKnowledgeComponents
                              join kc in db.KnowledgeComponents on map.KnowledgeComponentId equals kc.Id
                              where map.AssessableTaskVersionId == t.Id
                              orderby kc.Id
                              select kc.Name).ToArray() }).ToListAsync(token);
        foreach (var task in confirmed.Where(t => t.Components.Length > 0))
        {
            var name = rows.Single(v => v.Id == task.MaterialVersionId).Title;
            items.Add(new(task.MaterialVersionId, task.Id, $"{name} · zadatak v{task.VersionNumber}",
                task.Prompt, task.TaskTypeCode, task.Components));
        }
        return items;
    }

    internal async Task<HomeworkResponse<HomeworkLookup>> OptionsAsync(HomeworkScope scope, CancellationToken token)
    {
        if (scope.Search?.Length > 120 || scope.Students?.Length > StudentLimit)
            return new(HomeworkIssue.Invalid);
        var search = scope.Search?.Trim() ?? string.Empty;
        var source = await SourceAsync(scope.SourceLessonSessionId, token);
        if ((scope.SourceLessonSessionId.HasValue && source == null)
            || (scope.GroupId.HasValue && await GroupAsync(scope.GroupId, true, token) == null))
            return new(HomeworkIssue.Missing);

        List<HomeworkChoice> choices = [];
        List<HomeworkVersion> items = [];
        var limit = Page;
        switch (scope.Kind)
        {
            case "groups":
                choices = await Groups.Where(g => g.Status == GroupStatus.Active && g.ArchivedAtUtc == null
                        && g.Name.Contains(search)).OrderBy(g => g.Name).ThenBy(g => g.Id).Take(Page + 1)
                    .Select(g => new HomeworkChoice(g.Id, g.Name)).ToListAsync(token);
                break;
            case "students":
                var eligible = Eligible(scope.GroupId, scope.SourceLessonSessionId);
                if (scope.GroupId.HasValue) limit = StudentLimit;
                if (scope.Students is { Length: > 0 } ids) eligible = eligible.Where(s => ids.Contains(s.Id));
                if (search.Length > 0) eligible = eligible.Where(s => (s.FirstName + " " + s.LastName).Contains(search));
                choices = await Names(eligible).Take(limit + 1).ToListAsync(token);
                break;
            case "materials":
                var versions = await Available.Where(v => v.Title.Contains(search))
                    .OrderBy(v => v.Title).ThenBy(v => v.Id).Select(v => v.Id).Take(Page + 1).ToArrayAsync(token);
                items = await VersionsAsync(versions, [], token);
                items = items.OrderBy(i => Array.IndexOf(versions, i.VersionId)).ToList();
                break;
            case "tasks" when scope.VersionId is { } versionId:
                if (!await Available.AnyAsync(v => v.Id == versionId, token)) return new(HomeworkIssue.Missing);
                var taskIds = await db.AssessableTaskVersions.Where(t => t.MaterialVersionId == versionId && t.Prompt.Contains(search))
                    .OrderBy(t => t.SortOrder).ThenBy(t => t.Id).Select(t => t.Id).Take(Page + 1).ToArrayAsync(token);
                items = (await VersionsAsync([versionId], taskIds, token)).Where(v => v.TaskId.HasValue).ToList();
                break;
            case "pins" when scope.Items is { Length: > 0 and <= 20 } pins && !pins.Contains(null!):
                items = await VersionsAsync(pins.Select(p => p.VersionId).ToArray(),
                    pins.Where(p => p.TaskId.HasValue).Select(p => p.TaskId!.Value).ToArray(), token);
                items = items.Where(v => pins.Any(p => p.VersionId == v.VersionId && p.TaskId == v.TaskId)).ToList();
                break;
            case "source" when source != null:
                break;
            default:
                return new(HomeworkIssue.Invalid);
        }
        return new(HomeworkIssue.None, new(choices.Take(limit).ToArray(), items.Take(limit).ToArray(), source,
            choices.Count > limit || items.Count > limit));
    }
}
