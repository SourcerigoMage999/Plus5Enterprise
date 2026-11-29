using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Groups;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.Students;
using Plus5.Domain.Teaching;
using Plus5.Infrastructure.LessonPlanning;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;
using TeachingProgram = Plus5.Domain.Teaching.Program;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    [LocalSqlFact]
    public async Task StudentDiagnosticKeepsHistoryAndStablePagingWithCurrentFeedback()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase103@plus5.local", "PHASE103@PLUS5.LOCAL", Now);
            var grade = new SchoolGrade(Guid.NewGuid(), "G8-103", "8. razred", 8);
            var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "English", Now);
            var student = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Lana", "Kovač",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Group);
            var other = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Drugi", "Učenik",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Group);
            var group = new Group(Guid.NewGuid(), teacher.Id, program.Id, grade.Id,
                "Grupa 10.3", 4, GroupStatus.Active, Now);
            var model = new KnowledgeModel(Guid.NewGuid(), "PHASE103", "V1");
            var area = new KnowledgeArea(Guid.NewGuid(), model, "Grammar", 0);
            var leaf = new KnowledgeComponent(Guid.NewGuid(), model, area, "Tenses", 0);
            db.AddRange(teacher, grade, program, student, other, group, model, area, leaf,
                new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, student.Id, Now),
                new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, other.Id, Now));
            await db.SaveChangesAsync();
            model.Publish();
            await db.SaveChangesAsync();

            var first = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Prvi materijal");
            var second = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Drugi materijal");
            var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, null, group.Id, null, Now);
            var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Vježbati vremena.", Now, 45);
            var warmup = new LessonActivity(Guid.NewGuid(), version.Id, null, 0, "Uvod", LessonActivityPurpose.Engagement, 5);
            var activity = new LessonActivity(Guid.NewGuid(), version.Id, null, 1, "Provjera", LessonActivityPurpose.Practice, 40);
            db.AddRange(plan, version, warmup, activity, new LessonActivityMaterialVersion(activity.Id, first.MaterialVersionId));
            await db.SaveChangesAsync();
            var ready = await new EfLessonPlanConfirmationService(db).ConfirmAsync(teacher.Id, plan.Id,
                Convert.ToBase64String(plan.RowVersion), Convert.ToBase64String(version.RowVersion), CancellationToken.None);
            Assert.Equal(LessonPlanConfirmationFailure.None, ready.Failure);
            var started = await new EfLessonSessionService(db).StartAsync(teacher.Id, plan.Id, version.Id, null,
                Guid.NewGuid(), CancellationToken.None);
            var session = Assert.IsType<LessonSessionView>(started.View);
            var runtime = Assert.Single(session.Activities, item => item.SourceLessonActivityId == activity.Id);
            var participant = Assert.Single(session.Participants, item => item.StudentId == student.Id);
            var otherParticipant = Assert.Single(session.Participants, item => item.StudentId == other.Id);
            var service = new EfActivityRuntimeService(db);
            var query = new EfStudentDiagnosticQuery(db, TimeProvider.System);
            Assert.Equal(ActivityRuntimeFailure.None, (await service.TransitionAsync(teacher.Id, session.Id, runtime.Id,
                ActivityTransitionAction.Start, "Deferred", null, null, Guid.NewGuid(), 1, CancellationToken.None)).Failure);
            var firstAttempt = await service.SubmitAttemptAsync(teacher.Id, session.Id, runtime.Id, participant.Id,
                first.TaskVersionId, "B", Guid.NewGuid(), 2, CancellationToken.None);
            var secondAttempt = await service.SubmitAttemptAsync(teacher.Id, session.Id, runtime.Id, participant.Id,
                first.TaskVersionId, "B", Guid.NewGuid(), 3, CancellationToken.None);
            var firstId = Assert.IsType<StudentAttemptView>(firstAttempt.Attempt).Id;
            var secondId = Assert.IsType<StudentAttemptView>(secondAttempt.Attempt).Id;

            var pending = await query.ReadAsync(teacher.Id, session.Id, participant.Id, runtime.Id, 1, null, CancellationToken.None);
            var pendingPage = Assert.IsType<StudentDiagnosticPage>(pending.Page);
            var pendingSegment = Assert.Single(Assert.Single(pendingPage.Activities).Segments);
            var pendingTask = Assert.Single(pendingSegment.Tasks);
            Assert.Equal(firstId, Assert.Single(pendingTask.Attempts).Id);
            Assert.Equal(2, pendingSegment.SubmissionCount);
            Assert.Null(pendingSegment.CorrectTasks);
            Assert.Null(pendingTask.PossibleDifficulty);
            var serialized = JsonSerializer.Serialize(pendingPage, JsonSerializerOptions.Web);
            Assert.DoesNotContain("isCorrect", serialized, StringComparison.Ordinal);
            Assert.DoesNotContain("earnedPoints", serialized, StringComparison.Ordinal);
            Assert.DoesNotContain("maxPoints", serialized, StringComparison.Ordinal);
            Assert.DoesNotContain("possibleDifficulty", serialized, StringComparison.Ordinal);
            Assert.DoesNotContain("Drugi", serialized, StringComparison.Ordinal);
            var next = Assert.IsType<StudentDiagnosticCursor>(pending.Next);

            Assert.Equal(ActivityRuntimeFailure.None, (await service.ChangeMaterialAsync(teacher.Id, session.Id, runtime.Id,
                second.MaterialVersionId, Guid.NewGuid(), 4, CancellationToken.None)).Failure);
            var historicMaterial = await db.Materials.SingleAsync(item =>
                item.CurrentVersionId == first.MaterialVersionId);
            historicMaterial.Archive(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
            Assert.Equal(ActivityRuntimeFailure.None, (await service.SubmitAttemptAsync(teacher.Id, session.Id, runtime.Id,
                participant.Id, second.TaskVersionId, "A", Guid.NewGuid(), 5, CancellationToken.None)).Failure);
            Assert.Equal(ActivityRuntimeFailure.None, (await service.SubmitAttemptAsync(teacher.Id, session.Id, runtime.Id,
                otherParticipant.Id, second.TaskVersionId, "B", Guid.NewGuid(), 6, CancellationToken.None)).Failure);
            Assert.Equal(ActivityRuntimeFailure.None, (await service.ReleaseFeedbackAsync(teacher.Id, session.Id, runtime.Id,
                Guid.NewGuid(), 7, CancellationToken.None)).Failure);

            var continued = await query.ReadAsync(teacher.Id, session.Id, participant.Id, runtime.Id, 1, next, CancellationToken.None);
            var continuedPage = Assert.IsType<StudentDiagnosticPage>(continued.Page);
            var continuedSegment = Assert.Single(Assert.Single(continuedPage.Activities).Segments);
            var continuedTask = Assert.Single(continuedSegment.Tasks);
            Assert.Null(continued.Next);
            Assert.Equal(8, continuedPage.Revision);
            Assert.Equal(first.MaterialVersionId, continuedSegment.MaterialVersionId);
            Assert.Equal(first.TaskVersionId, continuedTask.Id);
            Assert.Equal("Tenses", Assert.Single(continuedTask.KnowledgeComponents));
            Assert.Equal(secondId, Assert.Single(continuedTask.Attempts).Id);
            Assert.True(continuedTask.PossibleDifficulty);

            Assert.Equal(ActivityRuntimeFailure.None, (await service.CorrectAttemptAsync(teacher.Id, session.Id, secondId,
                "A", "Provjera zapisa", Guid.NewGuid(), 8, CancellationToken.None)).Failure);
            var full = await query.ReadAsync(teacher.Id, session.Id, participant.Id, null, 25, null, CancellationToken.None);
            var current = Assert.IsType<StudentDiagnosticPage>(full.Page);
            Assert.Equal("Lana Kovač", current.ParticipantName);
            Assert.Equal(2, current.Activities.Count);
            Assert.Equal(0, current.Activities[0].SubmissionCount);
            var activityView = current.Activities[1];
            Assert.Equal(3, activityView.SubmissionCount);
            Assert.Equal(new[] { first.MaterialVersionId, second.MaterialVersionId },
                activityView.Segments.Select(item => item.MaterialVersionId));
            var correctedTask = Assert.Single(activityView.Segments[0].Tasks);
            var corrected = correctedTask.Attempts[1];
            Assert.False(correctedTask.PossibleDifficulty);
            Assert.False(corrected.Original.IsCorrect);
            Assert.True(corrected.Effective.IsCorrect);
            Assert.Equal("Provjera zapisa", Assert.Single(corrected.Corrections).Reason);
            Assert.Equal(1, activityView.Segments[0].CorrectTasks);
            Assert.Equal(9, await db.LessonSessions.Where(item => item.Id == session.Id).Select(item => item.Revision).SingleAsync());
            Assert.Empty(await db.EvidenceEvents.ToListAsync());
            Assert.Empty(await db.MasteryEstimates.ToListAsync());
            Assert.Equal(StudentDiagnosticFailure.NotFound,
                (await query.ReadAsync(Guid.NewGuid(), session.Id, participant.Id, null, 25, null, CancellationToken.None)).Failure);
            Assert.Equal(StudentDiagnosticFailure.NotFound,
                (await query.ReadAsync(teacher.Id, session.Id, Guid.NewGuid(), null, 25, null, CancellationToken.None)).Failure);
            Assert.Equal(StudentDiagnosticFailure.NotFound,
                (await query.ReadAsync(teacher.Id, session.Id, participant.Id, Guid.NewGuid(), 25, null, CancellationToken.None)).Failure);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }
}
