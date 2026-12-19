using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonHistoryQuery
{
    public async Task<LessonHistoryResult<IReadOnlyList<LessonHistoryOption>>> OptionsAsync(Guid teacherId, string kind,
        string? search, Guid? selectedId, CancellationToken token)
    {
        if (search?.Length > 120 || selectedId == Guid.Empty) return new(LessonHistoryFailure.Invalid);
        var candidates = Candidates(teacherId);
        var sessions = candidates.Select(row => row.Session.Id);
        var materials = UsedMaterials().Where(item => sessions.Contains(item.SessionId));
        var topics = KnowledgeReferences();
        var options = kind switch
        {
            "Student" => from student in db.Students.AsNoTracking()
                         where student.TeacherAccountId == teacherId && db.LessonSessionParticipants.Any(item =>
                             item.TeacherAccountId == teacherId && item.StudentId == student.Id && sessions.Contains(item.LessonSessionId))
                         select new OptionRow { Id = student.Id, Label = student.FirstName + " " + student.LastName },
            "Group" => from cohort in db.Groups.AsNoTracking()
                       where cohort.TeacherAccountId == teacherId && candidates.Any(row => row.Session.GroupId == cohort.Id)
                       select new OptionRow { Id = cohort.Id, Label = cohort.Name },
            "Program" => from program in db.Programs.AsNoTracking()
                         where materials.Any(item => item.Version.ProgramId == program.Id)
                         select new OptionRow { Id = program.Id, Label = program.Name },
            "Grade" => from grade in db.SchoolGrades.AsNoTracking()
                       where materials.Any(item => item.Version.SchoolGradeId == grade.Id)
                       select new OptionRow { Id = grade.Id, Label = grade.Name },
            "Topic" => from topic in db.KnowledgeComponents.AsNoTracking()
                       join model in db.KnowledgeModels.AsNoTracking() on topic.KnowledgeModelId equals model.Id
                       where topics.Any(item => item.ComponentId == topic.Id && sessions.Contains(item.SessionId))
                       select new OptionRow { Id = topic.Id, Label = topic.Name + " · " + model.Code + " / " + model.Version },
            "Material" => from version in db.MaterialVersions.AsNoTracking()
                          where materials.Any(item => item.Version.Id == version.Id)
                          select new OptionRow { Id = version.Id, Label = version.Title, MaterialVersion = version.VersionNumber },
            _ => null,
        };
        if (options is null) return new(LessonHistoryFailure.Invalid);
        if (selectedId.HasValue) options = options.Where(row => row.Id == selectedId);
        else if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            options = options.Where(row => row.Label.Contains(term));
        }

        var results = await options.OrderBy(row => row.Label).ThenBy(row => row.Id).Take(25).ToListAsync(token);
        return new(LessonHistoryFailure.None, results.Select(row => new LessonHistoryOption(row.Id,
            row.MaterialVersion is { } version ? string.Create(CultureInfo.InvariantCulture, $"{row.Label} · v{version}") : row.Label)).ToArray());
    }

    private sealed class OptionRow
    {
        public Guid Id { get; init; }
        public required string Label { get; init; }
        public int? MaterialVersion { get; init; }
    }
}
