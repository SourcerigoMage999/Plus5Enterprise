using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Application.Materials;
using Plus5.Domain.Evidence;
using Plus5.Domain.Groups;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Domain.Students;
using Plus5.Domain.Teaching;
using Plus5.Infrastructure.LessonPlanning;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;
using TeachingProgram = Plus5.Domain.Teaching.Program;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RuntimeSessionRequiresOneParticipantAndRevisionSafeMutations()
    {
        var session = new LessonSession(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), null, Guid.NewGuid(), null, Now);

        Assert.Equal(LessonSessionStatus.InProgress, session.Status);
        Assert.Equal(1, session.Revision);

        session.CommitMutation(1, Now.AddMinutes(1));
        Assert.Equal(2, session.Revision);
        Assert.Throws<InvalidOperationException>(() => session.CommitMutation(1, Now.AddMinutes(2)));
        Assert.Throws<ArgumentException>(() => new LessonSession(Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), null, null, null, Now));
    }

    [LocalSqlFact]
    public async Task StartRetryReorderAndRecoveryAreAtomicAndRevisionSafe()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase101@plus5.local", "PHASE101@PLUS5.LOCAL", Now);
            var grade = new SchoolGrade(Guid.NewGuid(), "G8-101", "8. razred 10.1", 8);
            var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "English", Now);
            var student = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Lana", "Kovač",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Individual);
            db.AddRange(teacher, grade, program, student);
            await db.SaveChangesAsync();

            var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, student.Id, null, null, Now);
            var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1,
                "Primijeniti ciljano znanje u stvarnom satu.", Now, 45);
            var first = new LessonActivity(Guid.NewGuid(), version.Id, null, 0, "Uvod",
                LessonActivityPurpose.Engagement, 10);
            var second = new LessonActivity(Guid.NewGuid(), version.Id, null, 1, "Vježba",
                LessonActivityPurpose.Practice, 35);
            db.AddRange(plan, version, first, second);
            await db.SaveChangesAsync();

            var confirmation = new EfLessonPlanConfirmationService(db);
            var ready = await confirmation.ConfirmAsync(teacher.Id, plan.Id,
                Convert.ToBase64String(plan.RowVersion), Convert.ToBase64String(version.RowVersion),
                CancellationToken.None);
            Assert.Equal(LessonPlanConfirmationFailure.None, ready.Failure);
            Assert.True(ready.View!.CanStartBoard);

            var service = new EfLessonSessionService(db);
            var operationId = Guid.NewGuid();
            var started = await service.StartAsync(teacher.Id, plan.Id, version.Id, null,
                operationId, CancellationToken.None);
            Assert.Equal(LessonSessionFailure.None, started.Failure);
            Assert.True(started.Created);
            Assert.Equal(1, started.View!.Revision);
            Assert.Equal([first.Id, second.Id], started.View.Activities.Select(item => item.SourceLessonActivityId));
            Assert.All(started.View.Activities, item => Assert.Equal("Pending", item.Status));

            var retried = await service.StartAsync(teacher.Id, plan.Id, version.Id, null,
                operationId, CancellationToken.None);
            Assert.Equal(started.View.Id, retried.View!.Id);
            Assert.False(retried.Created);
            Assert.Single(await db.LessonSessions.AsNoTracking().ToListAsync());

            var mismatch = await service.StartAsync(teacher.Id, plan.Id, version.Id,
                Guid.NewGuid(), operationId, CancellationToken.None);
            Assert.Equal(LessonSessionFailure.OperationMismatch, mismatch.Failure);

            var reversed = started.View.Activities.Reverse().Select(item => item.Id).ToArray();
            var reorderOperation = Guid.NewGuid();
            var reordered = await service.ReorderTimelineAsync(teacher.Id, started.View.Id,
                reorderOperation, 1, reversed, CancellationToken.None);
            Assert.Equal(LessonSessionFailure.None, reordered.Failure);
            Assert.Equal(2, reordered.View!.Revision);
            Assert.Equal(reversed, reordered.View.Activities.Select(item => item.Id));

            var reorderRetry = await service.ReorderTimelineAsync(teacher.Id, started.View.Id,
                reorderOperation, 1, reversed, CancellationToken.None);
            Assert.Equal(2, reorderRetry.View!.Revision);

            var stale = await service.ReorderTimelineAsync(teacher.Id, started.View.Id,
                Guid.NewGuid(), 1, reversed, CancellationToken.None);
            Assert.Equal(LessonSessionFailure.ConcurrencyConflict, stale.Failure);

            db.ChangeTracker.Clear();
            var recovered = await service.GetActiveAsync(teacher.Id, CancellationToken.None);
            Assert.Single(recovered);
            Assert.Equal(started.View.Id, recovered[0].Id);
            Assert.Equal(2, recovered[0].Revision);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    [LocalSqlFact]
    public async Task QuickCheckCommitsOnceWithExactVersionAndDeferredFeedback()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase102@plus5.local", "PHASE102@PLUS5.LOCAL", Now);
            var grade = new SchoolGrade(Guid.NewGuid(), "G8-102", "8. razred 10.2", 8);
            var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "English", Now);
            var student = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Lana", "Kovač",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Group);
            var otherStudent = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Petar", "Marić",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Group);
            var group = new Group(Guid.NewGuid(), teacher.Id, program.Id, grade.Id,
                "Grupa 10.2", 4, GroupStatus.Active, Now);
            var model = new KnowledgeModel(Guid.NewGuid(), "PHASE102", "V1");
            var area = new KnowledgeArea(Guid.NewGuid(), model, "Grammar", 0);
            var leaf = new KnowledgeComponent(Guid.NewGuid(), model, area, "Tenses", 0);
            db.AddRange(teacher, grade, program, student, otherStudent, group, model, area, leaf,
                new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, student.Id, Now),
                new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, otherStudent.Id, Now));
            await db.SaveChangesAsync();
            model.Publish();
            await db.SaveChangesAsync();
            var first = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Vježba A");
            var second = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Vježba B");
            var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, null, group.Id, null, Now);
            var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Vježbati glagolska vremena.", Now, 45);
            var activity = new LessonActivity(Guid.NewGuid(), version.Id, null, 0,
                "Provjera", LessonActivityPurpose.Practice, 45);
            db.AddRange(plan, version, activity, new LessonActivityMaterialVersion(activity.Id, first.MaterialVersionId));
            await db.SaveChangesAsync();
            var ready = await new EfLessonPlanConfirmationService(db).ConfirmAsync(teacher.Id, plan.Id,
                Convert.ToBase64String(plan.RowVersion), Convert.ToBase64String(version.RowVersion), CancellationToken.None);
            Assert.Equal(LessonPlanConfirmationFailure.None, ready.Failure);
            var sessions = new EfLessonSessionService(db);
            var started = await sessions.StartAsync(teacher.Id, plan.Id, version.Id, null,
                Guid.NewGuid(), CancellationToken.None);
            var session = Assert.IsType<LessonSessionView>(started.View);
            var runtimeActivity = Assert.Single(session.Activities);
            Assert.Equal(2, session.Participants.Count);
            var participant = Assert.Single(session.Participants, item => item.StudentId == student.Id);
            var service = new EfActivityRuntimeService(db);
            var active = await service.TransitionAsync(teacher.Id, session.Id, runtimeActivity.Id,
                ActivityTransitionAction.Start, "Deferred", null, null, Guid.NewGuid(), 1, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, active.Failure);
            Assert.Equal(2, active.Revision);

            var foreign = await service.SubmitAttemptAsync(Guid.NewGuid(), session.Id, runtimeActivity.Id,
                participant.Id, first.TaskVersionId, "B", Guid.NewGuid(), 2, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.NotFound, foreign.Failure);
            var wrongParticipant = await service.SubmitAttemptAsync(teacher.Id, session.Id, runtimeActivity.Id,
                Guid.NewGuid(), first.TaskVersionId, "B", Guid.NewGuid(), 2, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.NotFound, wrongParticipant.Failure);

            var operationId = Guid.NewGuid();
            async Task<ActivityRuntimeResult> SubmitAsync(Guid operation)
            {
                await using var parallelDb = new Plus5DbContext(options);
                return await new EfActivityRuntimeService(parallelDb).SubmitAttemptAsync(teacher.Id,
                    session.Id, runtimeActivity.Id, participant.Id, first.TaskVersionId, "B",
                    operation, 2, CancellationToken.None);
            }

            var competing = await Task.WhenAll(SubmitAsync(operationId), SubmitAsync(Guid.NewGuid()));
            var committed = Assert.Single(competing, result => result.Failure == ActivityRuntimeFailure.None);
            Assert.Single(competing, result => result.Failure == ActivityRuntimeFailure.ConcurrencyConflict);
            var attempt = Assert.IsType<StudentAttemptView>(committed.Attempt);
            Assert.Equal(1, attempt.AttemptNumber);
            Assert.Equal(student.Id, attempt.StudentId);
            Assert.False(await db.StudentAttempts.AnyAsync(item => item.StudentId == otherStudent.Id));
            Assert.Null(attempt.IsCorrect);
            var committedOperation = await db.StudentAttempts.AsNoTracking()
                .Where(item => item.Id == attempt.Id).Select(item => item.OperationId).SingleAsync();
            Assert.Equal(attempt, (await SubmitAsync(committedOperation)).Attempt);
            Assert.Null(Assert.Single(Assert.Single((await sessions.GetAsync(teacher.Id, session.Id,
                CancellationToken.None)).View!.Activities).Attempts).IsCorrect);

            db.ChangeTracker.Clear();
            var paused = await service.TransitionAsync(teacher.Id, session.Id, runtimeActivity.Id,
                ActivityTransitionAction.Pause, null, null, null, Guid.NewGuid(), 3, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, paused.Failure);
            var resumed = await service.TransitionAsync(teacher.Id, session.Id, runtimeActivity.Id,
                ActivityTransitionAction.Resume, null, null, null, Guid.NewGuid(), 4, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, resumed.Failure);
            var changed = await service.ChangeMaterialAsync(teacher.Id, session.Id, runtimeActivity.Id,
                second.MaterialVersionId, Guid.NewGuid(), 5, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, changed.Failure);
            var instruction = await service.GetInstructionAsync(teacher.Id, session.Id,
                runtimeActivity.Id, 1, CancellationToken.None);
            Assert.Equal("Vježba B", instruction?.Title);
            Assert.Null(await service.GetInstructionAsync(Guid.NewGuid(), session.Id,
                runtimeActivity.Id, 1, CancellationToken.None));
            var released = await service.ReleaseFeedbackAsync(teacher.Id, session.Id, runtimeActivity.Id,
                Guid.NewGuid(), 6, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, released.Failure);
            var restored = Assert.Single((await sessions.GetAsync(teacher.Id, session.Id,
                CancellationToken.None)).View!.Activities);
            Assert.Equal(second.TaskVersionId, restored.CurrentAssessableTaskVersionId);
            Assert.Equal(first.TaskVersionId, Assert.Single(restored.Attempts).AssessableTaskVersionId);
            Assert.Equal(false, Assert.Single(restored.Attempts).IsCorrect);
            Assert.Equal(2, restored.MaterialUsages.Count);
            Assert.NotNull(restored.MaterialUsages[0].EndedAtUtc);
            Assert.Null(restored.MaterialUsages[1].EndedAtUtc);
            var correction = await service.CorrectAttemptAsync(teacher.Id, session.Id, attempt.Id,
                "A", "Ispravak pogrešno odabrane opcije", Guid.NewGuid(), 7, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, correction.Failure);
            Assert.False((await db.StudentAttempts.AsNoTracking().SingleAsync()).IsCorrect);
            Assert.True((await db.StudentAttemptCorrections.AsNoTracking().SingleAsync()).IsCorrect);
            Assert.Empty(await db.EvidenceEvents.ToListAsync());
            Assert.Empty(await db.MasteryEstimates.ToListAsync());
            var immutable = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.StudentAttempts SET SelectedOptionKey = N'A' WHERE Id = {attempt.Id}"));
            Assert.Equal(51223, immutable.Number);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static async Task<(Guid MaterialVersionId, Guid TaskVersionId)> AddQuickCheckMaterialAsync(
        Plus5DbContext db, Guid teacherId, KnowledgeModel model, KnowledgeComponent component, string title)
    {
        var material = new Material(Guid.NewGuid(), teacherId, Now);
        var version = new MaterialVersion(Guid.NewGuid(), material, 1, title, "WORKSHEET", Now);
        var file = new MaterialFile(Guid.NewGuid(), material, version, MaterialFileFormat.Pdf,
            "vjezba.pdf", "application/pdf", 1024, "R2", "quarantine", Now);
        file.MarkUploaded(1024, new string('A', 64), Now);
        file.StartScanning(Now);
        file.MarkClean(Now);
        var task = new AssessableTask(Guid.NewGuid(), material, Now);
        Assert.True(QuickCheckAuthoringPayloadRegistry.TryCreate(["Already", "Ever"], 0,
            out var json, out var correct));
        var taskVersion = new AssessableTaskVersion(Guid.NewGuid(), task, version, 1, 0,
            "Odaberi odgovor.", AssessableTaskVersion.SingleChoiceQuickCheckTypeCode, 1,
            EvidenceType.Recognition, 1m, Now, correct, authoringPayloadJson: json);
        db.AddRange(material, version, file, task, taskVersion,
            new AssessableTaskVersionKnowledgeComponent(taskVersion, version, component, model, isLeaf: true));
        await db.SaveChangesAsync();
        version.Activate(file, Now);
        await db.SaveChangesAsync();
        await db.Entry(material).ReloadAsync();
        if (material.CurrentVersionId != version.Id)
        {
            material.SetCurrentVersion(version, Now);
            await db.SaveChangesAsync();
        }
        return (version.Id, taskVersion.Id);
    }

    [LocalSqlFact]
    public async Task SqlGuardsProtectRuntimeAnchorsSnapshotsAndAppendOnlyLedgers()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase101-guards@plus5.local",
                "PHASE101-GUARDS@PLUS5.LOCAL", Now);
            var grade = new SchoolGrade(Guid.NewGuid(), "G8-101-G", "8. razred 10.1 G", 8);
            var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "English", Now);
            var student = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Ema", "Barić",
                StudentStatus.Active, Now, program.Id, DeliveryMode.Individual);
            db.AddRange(teacher, grade, program, student);
            await db.SaveChangesAsync();
            var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, student.Id, null, null, Now);
            var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Sigurna izvedba.", Now);
            var activity = new LessonActivity(Guid.NewGuid(), version.Id, null, 0, "Aktivnost",
                LessonActivityPurpose.Practice, 45);
            db.AddRange(plan, version, activity);
            await db.SaveChangesAsync();
            var confirmation = new EfLessonPlanConfirmationService(db);
            await confirmation.ConfirmAsync(teacher.Id, plan.Id, Convert.ToBase64String(plan.RowVersion),
                Convert.ToBase64String(version.RowVersion), CancellationToken.None);
            var started = await new EfLessonSessionService(db).StartAsync(teacher.Id, plan.Id,
                version.Id, null, Guid.NewGuid(), CancellationToken.None);
            Assert.Equal(LessonSessionFailure.None, started.Failure);
            var sessionView = Assert.IsType<LessonSessionView>(started.View);

            var anchor = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($$"""
                UPDATE [LessonSessions] SET [StartedAtUtc] = DATEADD(MINUTE, 1, [StartedAtUtc]), [Revision] = [Revision] + 1
                WHERE [Id] = {{sessionView.Id}};
                """));
            Assert.Equal(51201, anchor.Number);

            var snapshot = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($$"""
                UPDATE [LessonSessionActivities] SET [Name] = N'Retroaktivna promjena'
                WHERE [LessonSessionId] = {{sessionView.Id}};
                """));
            Assert.Equal(51204, snapshot.Number);

            var operationId = await db.LessonSessionOperations.AsNoTracking()
                .Where(item => item.LessonSessionId == sessionView.Id)
                .Select(item => item.Id).SingleAsync();
            var ledger = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlInterpolatedAsync($$"""
                DELETE FROM [LessonSessionOperations] WHERE [Id] = {{operationId}};
                """));
            Assert.Equal(51209, ledger.Number);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static (DbContextOptions<Plus5DbContext> Options, string DatabaseName) CreateDatabase()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("PLUS5_TEST_SQL_CONNECTION_STRING"));
        Assert.True(connection.DataSource is "localhost,1433" or "127.0.0.1,1433"
            or "database,1433" or "host.docker.internal,1433");
        var databaseName = "Plus5_Phase101Test_" + Guid.NewGuid().ToString("N");
        connection.InitialCatalog = databaseName;
        return (new DbContextOptionsBuilder<Plus5DbContext>().UseSqlServer(connection.ConnectionString).Options, databaseName);
    }

    private static async Task DeleteDatabase(DbContextOptions<Plus5DbContext> options, string databaseName)
    {
        await using var cleanup = new Plus5DbContext(options);
        Assert.Equal(databaseName, cleanup.Database.GetDbConnection().Database);
        await cleanup.Database.EnsureDeletedAsync();
    }

    private sealed class LocalSqlFactAttribute : FactAttribute
    {
        public LocalSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PLUS5_TEST_SQL_CONNECTION_STRING")))
                Skip = "Local disposable SQL credentials required.";
        }
    }
}
