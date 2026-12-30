using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Homework;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Groups;
using Plus5.Domain.Homework;
using Plus5.Domain.Identity;
using Plus5.Domain.Materials;
using Plus5.Infrastructure.Homework;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;
using static Plus5.Application.Homework.HomeworkIssue;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    private static readonly CancellationToken NoCancellation = CancellationToken.None;

    [Fact]
    public void HomeworkEditorDoesNotRewriteContentAndRequiresDeadlineReason()
    {
        var item = new HomeworkAssignment(Guid.NewGuid(), "Čitanje", Now);
        item.SelectStudent(Guid.NewGuid());
        item.Activate(Now, null);
        Assert.Throws<InvalidOperationException>(() => item.EditDraft("Novi sadržaj", null, null, null, [], [], Now));
        Assert.Throws<InvalidOperationException>(() => item.ChangeDue(Now.AddHours(1), "  ", Now));
        Assert.Throws<InvalidOperationException>(() => item.ChangeDue(Now, "Rok", Now));
        Assert.Equal(2, item.Revision);
        Assert.Equal("Čitanje", item.Title);
    }

    private static UserAccount NewHomeworkOwner() =>
        new(Guid.NewGuid(), "hw122@example.test", "HW122@EXAMPLE.TEST", Now);

    [LocalSqlFact]
    public async Task HomeworkEditorDirectCommitRollbackConcurrentRetryAndSnapshot()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = NewHomeworkOwner();
            var (group, students) = await SeedHomeworkAsync(db, teacher, Now);
            var teacherId = teacher.Id;
            var first = students[0].Id;
            var second = students[1].Id;
            var members = students.Take(3).Select(s => new GroupMembership(Guid.NewGuid(), teacherId,
                group.Id, s.Id, Now.AddDays(-1))).ToArray();
            db.AddRange(members);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var protection = new EphemeralDataProtectionProvider();
            var service = new EfHomeworkEditor(db, TimeProvider.System, protection);
            var draft = new HomeworkDraft("Pisanje", Instructions: "Napiši tri rečenice.", GroupId: group.Id,
                Recipients: [first, second], Due: DateTimeOffset.UtcNow.AddDays(1));
            var request = new HomeworkCommand("activate", Guid.NewGuid(), 0, Draft: draft);

            async Task<HomeworkCommand> Confirm(HomeworkCommand c)
            {
                var response = await service.PreviewAsync(teacherId, c, NoCancellation);
                Assert.Equal(None, response.Issue);
                return c with { ConfirmationToken = response.Value!.ConfirmationToken };
            }
            var confirmed = await Confirm(request);
            async Task<HomeworkIssue> Issue(HomeworkCommand c) => (await service.ExecuteAsync(teacherId, c, NoCancellation)).Issue;
            Assert.Equal(Confirmation, await Issue(request));
            Assert.Equal(Confirmation, await Issue(confirmed with { Draft = draft with { Title = "Izmjena" } }));
            Assert.Equal(Confirmation, await Issue(confirmed with { Draft = draft with { Recipients = [first] } }));
            Assert.Equal(Invalid, (await service.PreviewAsync(teacherId, request with
                { Draft = draft with { GroupId = null } }, NoCancellation)).Issue);
            Assert.Equal(Empty, (await service.PreviewAsync(teacherId, request with
                { Draft = draft with { Recipients = [] } }, NoCancellation)).Issue);
            var leaving = await db.GroupMemberships.SingleAsync(m => m.Id == members[2].Id);
            leaving.End(Now.AddMinutes(2));
            await db.SaveChangesAsync();
            var departed = request with { Draft = draft with { Recipients = [members[2].StudentId] } };
            Assert.Equal(Missing, (await service.PreviewAsync(teacherId, departed, NoCancellation)).Issue);
            Assert.Equal(Confirmation, await Issue(confirmed));
            confirmed = await Confirm(request);

            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER TR_Hw122_TestRollback ON HomeworkOperations AFTER INSERT AS
                THROW 52280, 'Forced final write failure.', 1;
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => Issue(confirmed));
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER TR_Hw122_TestRollback");
            Assert.False(await db.Set<HomeworkAssignment>().AnyAsync(a => a.Title == draft.Title));
            Assert.False(await db.Set<HomeworkOperation>().AnyAsync());

            async Task<HomeworkResponse<HomeworkReceipt>> Concurrent(HomeworkCommand c)
            {
                await using var caller = new Plus5DbContext(options);
                return await new EfHomeworkEditor(caller, TimeProvider.System, protection).ExecuteAsync(teacherId, c, NoCancellation);
            }
            var results = await Task.WhenAll(Concurrent(confirmed), Concurrent(confirmed));
            Assert.Equal(None, results[0].Issue);
            Assert.Equal(results[0], results[1]);
            var receipt = Assert.IsType<HomeworkReceipt>(results[0].Value);
            Assert.Equal(OperationMismatch, await Issue(confirmed with { Draft = draft with { Goal = "Drugo" } }));
            var works = await db.Set<HomeworkSubmission>().Where(s => s.AssignmentId == receipt.Id).ToListAsync();
            Assert.Equal(2, works.Count);
            Assert.All(works, s => { Assert.Null(s.SubmittedAtUtc); Assert.Null(s.ReviewedAtUtc); });
            var member = await db.GroupMemberships.SingleAsync(m => m.Id == members[0].Id);
            member.End(Now.AddMinutes(3));
            await db.SaveChangesAsync();
            var latest = await service.GetAsync(teacherId, receipt.Id, NoCancellation);
            Assert.Equal(2, latest.Value!.Students.Count);
            Assert.Equal(Missing, (await service.GetAsync(Guid.NewGuid(), receipt.Id, NoCancellation)).Issue);
            Assert.Equal(Missing, (await service.ExecuteAsync(Guid.NewGuid(), confirmed, NoCancellation)).Issue);
            var change = new HomeworkCommand("deadline", Guid.NewGuid(), receipt.Revision, receipt.Id, Reason: "Bolest učenika");
            Assert.Equal(Invalid, await Issue(change with { Reason = "" }));
            Assert.Equal(None, await Issue(change));
            Assert.Equal(None, await Issue(change));
            var history = Assert.Single((await service.GetAsync(teacherId, receipt.Id, NoCancellation)).Value!.Changes);
            Assert.Equal(draft.Due, history.Previous);
            Assert.Null(history.Due);
            Assert.Equal(Changed, await Issue(change with { OperationId = Guid.NewGuid() }));
            Assert.Equal(Changed, await Issue(new("draft", Guid.NewGuid(), history.Revision, receipt.Id, draft)));

            var save = new HomeworkCommand("draft", Guid.NewGuid(), 0, Draft: new("Samo naslov"));
            var saved = Assert.IsType<HomeworkReceipt>((await service.ExecuteAsync(teacherId, save, NoCancellation)).Value);
            Assert.Equal(saved, (await service.ExecuteAsync(teacherId, save, NoCancellation)).Value);
            var one = new HomeworkDraft("Riješi u bilježnici", Instructions: "Str. 14", Recipients: [second]);
            var update = new HomeworkCommand("draft", Guid.NewGuid(), saved.Revision, saved.Id, one);
            var activate = await Confirm(update with { Action = "activate", OperationId = Guid.NewGuid() });
            var race = await Task.WhenAll(Concurrent(update), Concurrent(activate));
            Assert.Single(race, res => res.Issue == None);
            Assert.Single(race, res => res.Issue == Changed);
            var copy = new HomeworkCommand("duplicate", Guid.NewGuid(), history.Revision, receipt.Id);
            var clone = await service.ExecuteAsync(teacherId, copy, NoCancellation);
            Assert.Equal(None, clone.Issue);
            Assert.Equal(clone, await service.ExecuteAsync(teacherId, copy, NoCancellation));
            var cloned = (await service.GetAsync(teacherId, clone.Value!.Id, NoCancellation)).Value!;
            Assert.Equal("Draft", cloned.Status);
            Assert.Empty(cloned.Students);
            Assert.Null(cloned.Draft.GroupId);
            Assert.Null(cloned.Draft.Due);
            Assert.Equal(draft.Title, cloned.Draft.Title);
            var student = await db.Students.SingleAsync(s => s.Id == first);
            student.Archive(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
            Assert.Equal(Missing, (await service.PreviewAsync(teacherId, request with
                { Draft = draft with { GroupId = null, Recipients = [first] } }, NoCancellation)).Issue);
            Assert.Equal(history.Revision, (await service.GetAsync(teacherId, receipt.Id, NoCancellation)).Value!.Revision);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    [LocalSqlFact]
    public async Task HomeworkEditorRequiresExactOwnedVersionsAndHistoricalParticipants()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = NewHomeworkOwner();
            var fixture = await SeedScheduledClosureAsync(db, teacher);
            var closure = CreateClosure(db);
            var preview = (await closure.PreviewAsync(teacher.Id, fixture.SessionId, 1, NoCancellation)).Value!;
            var skipped = await new EfActivityRuntimeService(db).TransitionAsync(teacher.Id, fixture.SessionId,
                fixture.PendingActivityId, ActivityTransitionAction.Skip, null, null, "Nema vremena",
                Guid.NewGuid(), preview.Revision, NoCancellation);
            var completed = await closure.CompleteAsync(teacher.Id, fixture.SessionId,
                new CompleteLessonRequest(Guid.NewGuid(), skipped.Revision!.Value, true, "PartiallyAchieved", true,
                    [new(fixture.AttemptId, "IncludeAsEvidence", "MinorAssistance", null)], "Privatno",
                    null, "Privatna napomena", "Vježbaj vremena"), NoCancellation);
            Assert.Equal(LessonClosureFailure.None, completed.Failure);
            db.ChangeTracker.Clear();
            var service = new EfHomeworkEditor(db, TimeProvider.System, new EphemeralDataProtectionProvider());
            var library = (await service.OptionsAsync(teacher.Id, new(Kind: "materials"), NoCancellation)).Value!;
            var version = Assert.Single(library.Content);
            var tasks = await service.OptionsAsync(teacher.Id, new(Kind: "tasks", VersionId: version.VersionId), NoCancellation);
            var task = Assert.Single(tasks.Value!.Content);
            Assert.NotEmpty(task.Components);
            var linked = new HomeworkDraft("Provjera", SourceLessonSessionId: fixture.SessionId,
                Recipients: [fixture.StudentId], Items: [new(version.VersionId, task.TaskId)]);
            var draft = new HomeworkCommand("draft", Guid.NewGuid(), 0, Draft: linked);
            var saved = await service.ExecuteAsync(teacher.Id, draft, NoCancellation);
            Assert.Equal(None, saved.Issue);
            var form = (await service.GetAsync(teacher.Id, saved.Value!.Id, NoCancellation)).Value!;
            Assert.Equal("Vježbaj vremena", form.Source!.Suggestion);
            Assert.Null(form.Draft.Instructions);
            Assert.Equal(linked.Items, form.Draft.Items);
            var cmd = new HomeworkCommand("activate", Guid.NewGuid(), form.Revision, form.Id, linked);
            Assert.Equal(Missing, (await service.PreviewAsync(Guid.NewGuid(), cmd, NoCancellation)).Issue);
            Assert.Equal(Missing, (await service.PreviewAsync(teacher.Id, cmd with
                { Draft = linked with { Recipients = [Guid.NewGuid()] } }, NoCancellation)).Issue);
            Assert.Equal(Unavailable, (await service.PreviewAsync(teacher.Id, cmd with
                { Draft = linked with { Items = [new(Guid.NewGuid(), task.TaskId)] } }, NoCancellation)).Issue);

            var other = await service.ExecuteAsync(teacher.Id, draft with { OperationId = Guid.NewGuid() }, NoCancellation);
            var pending = cmd with { AssignmentId = other.Value!.Id, OperationId = Guid.NewGuid() };
            var pendingReview = await service.PreviewAsync(teacher.Id, pending, NoCancellation);
            Assert.Equal(None, pendingReview.Issue);
            var proof = (await service.PreviewAsync(teacher.Id, cmd, NoCancellation)).Value!;
            Assert.Equal(None, (await service.ExecuteAsync(teacher.Id, cmd with
                { ConfirmationToken = proof.ConfirmationToken }, NoCancellation)).Issue);
            Assert.Single(await db.Set<HomeworkContentItem>().Where(i => i.AssignmentId == form.Id).ToListAsync());
            var history = await service.GetAsync(teacher.Id, form.Id, NoCancellation);
            var linkedCopy = new HomeworkCommand("duplicate", Guid.NewGuid(), history.Value!.Revision, form.Id);
            var copy = (await service.ExecuteAsync(teacher.Id, linkedCopy, NoCancellation)).Value!;
            var content = (await service.GetAsync(teacher.Id, copy.Id, NoCancellation)).Value!.Draft;
            Assert.Null(content.SourceLessonSessionId);
            Assert.Equal(linked.Items, content.Items);
            var ownership = await service.OptionsAsync(Guid.NewGuid(), new(Kind: "materials"), NoCancellation);
            Assert.Empty(ownership.Value!.Content);
            var voided = await closure.VoidAsync(teacher.Id, fixture.SessionId,
                new VoidLessonRequest(Guid.NewGuid(), completed.Value!.Revision, "Pogrešno evidentiran sat", true, true), NoCancellation);
            Assert.Equal(LessonClosureFailure.None, voided.Failure);
            Assert.Equal(Changed, (await service.ExecuteAsync(teacher.Id, pending with
                { ConfirmationToken = pendingReview.Value!.ConfirmationToken }, NoCancellation)).Issue);
            var retained = (await service.GetAsync(teacher.Id, form.Id, NoCancellation)).Value!;
            Assert.True(retained.Source!.Voided);
            Assert.Equal("Active", retained.Status);
            db.ChangeTracker.Clear();
            var material = await db.Materials.SingleAsync(m => m.CurrentVersionId == version.VersionId);
            material.Archive(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
            Assert.Equal(Unavailable, (await service.ExecuteAsync(teacher.Id, linkedCopy with
                { OperationId = Guid.NewGuid() }, NoCancellation)).Issue);
            Assert.Equal(linked.Items, (await service.GetAsync(teacher.Id, form.Id, NoCancellation)).Value!.Draft.Items);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }
}
