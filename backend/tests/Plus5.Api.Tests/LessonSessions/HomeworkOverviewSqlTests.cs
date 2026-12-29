using Microsoft.EntityFrameworkCore;
using Plus5.Application.Homework;
using Plus5.Domain.Groups;
using Plus5.Domain.Homework;
using Plus5.Domain.Identity;
using Plus5.Domain.Students;
using Plus5.Domain.Teaching;
using Plus5.Infrastructure.Homework;
using Plus5.Infrastructure.Persistence;
using TeachingProgram = Plus5.Domain.Teaching.Program;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    [Fact]
    public void HomeworkOverviewRejectsInvalidSnapshots()
    {
        var item = new HomeworkAssignment(Guid.NewGuid(), "Vježba", Now);
        Assert.Throws<InvalidOperationException>(() => item.Activate(Now, null));
        var student = Guid.NewGuid();
        item.SelectStudent(student);
        Assert.Throws<InvalidOperationException>(() => item.SelectStudent(Guid.NewGuid()));
        item.Activate(Now, null);
        Assert.Throws<InvalidOperationException>(() => item.SelectStudent(student));
        Assert.Throws<InvalidOperationException>(() => new HomeworkSubmission(item, student, null, Now));
    }

    private sealed class HomeworkClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [LocalSqlFact]
    public async Task HomeworkOverviewMixedGroupDeadlinesIsolationAndMigration()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "teacher121@example.test", "TEACHER121@EXAMPLE.TEST", Now);
            var query = new EfHomeworkOverviewQuery(db, new HomeworkClock());
            var (group, students) = await SeedHomeworkAsync(db, teacher, Now);
            async Task<HomeworkOverview> Read(HomeworkFilter filter) =>
                Assert.IsType<HomeworkOverview>((await query.ReadAsync(teacher.Id, filter, default)).Data);

            var all = await Read(new(PageSize: 1));
            Assert.Equal(6, all.Assignments);
            Assert.Equal(1, all.Overdue);
            Assert.Equal(1, all.Upcoming);
            Assert.Equal(1, all.Waiting);
            var ids = new HashSet<Guid>();
            for (var page = all; ; page = await Read(new(PageSize: 1, Cursor: page.NextCursor)))
            {
                Assert.True(ids.Add(Assert.Single(page.Rows).Id));
                if (page.NextCursor == null) break;
            }
            Assert.Equal(6, ids.Count);
            var row = Assert.Single((await Read(new(Tab: "Overdue", GroupId: group.Id))).Rows);
            Assert.Equal((6, 3, 1, 1), (row.Total, row.Submitted, row.Waiting, row.Late));
            Assert.Equal(row.Id, Assert.Single((await Read(new(Tab: "Waiting"))).Rows).Id);
            var personal = Assert.Single((await Read(new(StudentId: students[0].Id, Tab: "Reviewed", Search: "Perfect"))).Rows);
            Assert.Equal((1, 1, false), (personal.Total, personal.Submitted, personal.Overdue));
            Assert.Empty((await Read(new(StudentId: students[3].Id, Tab: "Waiting"))).Rows);
            Assert.Single((await Read(new(Due: "Upcoming", Sort: "Due"))).Rows);
            Assert.Equal(1, (await Read(new(Tab: "Draft"))).Assignments);
            Assert.Equal(5, (await Read(new(Tab: "Active"))).Assignments);
            Assert.Equal(1, (await Read(new(From: new(2026, 3, 29), Through: new(2026, 3, 29)))).Assignments);
            Assert.Equal(HomeworkFailure.Invalid, (await query.ReadAsync(teacher.Id, new(Cursor: all.NextCursor), default)).Failure);
            var member = new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, students[0].Id, Now.AddDays(-7));
            db.Add(member);
            await db.SaveChangesAsync();
            member.End(Now);
            await db.SaveChangesAsync();
            var archived = await db.Students.SingleAsync(s => s.Id == students[0].Id);
            archived.Archive(Now.AddMinutes(1));
            await db.SaveChangesAsync();
            Assert.Equal(6, Assert.Single((await Read(new(GroupId: group.Id, Tab: "Overdue"))).Rows).Total);
            Assert.Equal(1, Assert.Single((await Read(new(StudentId: archived.Id, Search: "Perfect"))).Rows).Total);
            Assert.Empty((await Read(new(StudentId: students[5].Id, Search: "Reading"))).Rows);
            var foreign = new UserAccount(Guid.NewGuid(), "other121@example.test", "OTHER121@EXAMPLE.TEST", Now);
            db.Add(foreign);
            await db.SaveChangesAsync();
            Assert.Equal(0, (await query.ReadAsync(foreign.Id, new(), default)).Data!.Assignments);
            Assert.Equal(HomeworkFailure.Missing, (await query.ReadAsync(foreign.Id, new(StudentId: students[0].Id), default)).Failure);
            Assert.Empty((await query.OptionsAsync(foreign.Id, "Group", null, null, default)).Data!);
            var frozen = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
                db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM HomeworkAssignmentRecipients WHERE AssignmentId={row.Id} AND StudentId={students[4].Id}"));
            Assert.Equal(547, frozen.Number); // Recipient is referenced by its stable submission identity.
            var other = new HomeworkAssignment(foreign.Id, "Tuđa", Now);
            other.SelectStudent(students[0].Id);
            db.Add(other);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    public static async Task<(Group Group, Student[] Students)> SeedHomeworkAsync(Plus5DbContext db, UserAccount teacher, DateTimeOffset now)
    {
        var grade = new SchoolGrade(Guid.NewGuid(), "G8-121", "8. razred 12.1", 8);
        var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "Engleski jezik", now);
        var group = new Group(Guid.NewGuid(), teacher.Id, program.Id, grade.Id, "Engleski B1", 8, GroupStatus.Active, now);
        string[] names = { "Lana", "Filip", "Ana", "Mia", "Ivan", "Luka" };
        var students = names.Select(name =>
            new Student(Guid.NewGuid(), teacher.Id, grade.Id, name, "Primjer", StudentStatus.Active, now, program.Id, DeliveryMode.Group)).ToArray();
        db.AddRange(teacher, grade, program, group);
        db.AddRange(students);
        await db.SaveChangesAsync();

        async Task Add(string title, DateTimeOffset assigned, DateTimeOffset? due, int count, int received, int reviewed, bool draft = false)
        {
            var assignment = new HomeworkAssignment(teacher.Id, title, assigned.AddHours(-1), count > 1 ? group.Id : null);
            foreach (var student in students.Take(count)) assignment.SelectStudent(student.Id);
            db.Add(assignment);
            await db.SaveChangesAsync();
            if (draft) return;
            assignment.Activate(assigned, due);
            await db.SaveChangesAsync();
            for (var index = 0; index < count; index++)
            {
                var time = due < now && index == 2 ? due.Value.AddMinutes(1) : due < now ? due.Value : assigned.AddMinutes(10);
                db.Add(new HomeworkSubmission(assignment, students[index].Id, index < received ? time : null,
                    index < reviewed ? time.AddMinutes(1) : null));
            }
            await db.SaveChangesAsync();
        }

        await Add("Present Perfect · vježba", now.AddHours(-6), now.AddHours(-1), 6, 3, 2);
        await Add("My favourite holiday", now.AddHours(-8), now, 1, 0, 0);
        await Add("Reading · The lost key", now.AddDays(-1), now.AddHours(168), 4, 4, 4);
        await Add("Nepravilni glagoli", now.AddDays(-2), null, 2, 1, 1);
        await Add("Priprema za ponavljanje", now.AddDays(-3), null, 1, 0, 0, true);
        await Add("Proljeće", new DateTimeOffset(2026, 3, 28, 23, 0, 0, TimeSpan.Zero), null, 1, 0, 0);
        db.ChangeTracker.Clear();
        return (group, students);
    }
}
