using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Groups;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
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
    public async Task LiveLessonSummaryKeepsReadyBaselineAndHidesMixedFeedbackUntilCommit()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase104@plus5.local", "PHASE104@PLUS5.LOCAL", Now);
            var fixture = await SetupLiveSummaryFixtureAsync(db, teacher);
            var query = new EfLiveLessonSummaryQuery(db, new SummaryClock(DateTimeOffset.UtcNow.AddMinutes(10)));

            var initial = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(), CancellationToken.None)).Summary);
            Assert.Equal(fixture.BaselineId, initial.BaselinePlanVersionId);
            Assert.Equal(1, initial.BaselineVersionNumber);
            Assert.Equal("Vježbati vremena.", initial.Goal);
            Assert.Equal(1, initial.Progress.Planned.Completed);
            Assert.Equal(1, initial.Progress.Planned.Partial);
            Assert.Equal(1, initial.Progress.Planned.Skipped);
            Assert.Equal(1, initial.Progress.Planned.Pending);
            Assert.Equal(1, initial.Progress.Planned.InProgress);
            Assert.Equal(1, initial.Progress.AdHoc.Pending);
            Assert.Equal(100m / 6m, initial.Progress.FullyCompletedPercent);
            Assert.Equal(20m, initial.Progress.PlannedFullyCompletedPercent);
            Assert.Equal(60, initial.Time.PlannedTotalMinutes);
            Assert.Equal(50, initial.Time.PlannedActivitiesMinutes);
            Assert.Equal(4, initial.Time.AdHocRemainingMinutes);
            Assert.True(initial.Time.ElapsedSeconds >= 600);
            Assert.True(initial.Time.MeasuredActiveSeconds >= 600);
            var active = Assert.Single(initial.Activities.Items, item => item.Id == fixture.DeferredActivityId);
            Assert.Equal(0, active.RuntimeSortOrder);
            Assert.Equal(1, active.PlannedSortOrder);
            Assert.Equal(3, active.ActualStartOrder);
            Assert.NotNull(active.MeasuredActiveSeconds);
            Assert.True(initial.Time.PlannedRemainingSeconds is >= 600 and <= 1200);
            Assert.Equal(new LiveSummaryCoverage(3, 2, 1, 6), initial.Coverage);
            Assert.Equal("HiddenPendingFeedback", initial.Accuracy.Status);
            Assert.Equal("NotAvailable", Assert.Single(initial.Participants.Items, item => item.Name == "Iva Jurić").Accuracy.Status);
            Assert.Equal("NoSubmission", Assert.Single(initial.Participants.Items, item => item.Name == "Iva Jurić").SubmissionStatus);
            Assert.DoesNotContain("Novi Učenik", initial.Participants.Items.Select(item => item.Name));
            var json = JsonSerializer.Serialize(initial, JsonSerializerOptions.Web);
            Assert.DoesNotContain("correctCount", json, StringComparison.Ordinal);
            Assert.DoesNotContain("evaluatedCount", json, StringComparison.Ordinal);
            Assert.DoesNotContain("selectedOption", json, StringComparison.OrdinalIgnoreCase);

            var shown = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(fixture.ImmediateActivityId), CancellationToken.None)).Summary);
            Assert.Equal(new LiveSummaryAccuracy("Available", 2, 1, 50m), shown.Accuracy);
            var nobody = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(ParticipantId: fixture.NonSubmitterId), CancellationToken.None)).Summary);
            Assert.Equal(new LiveSummaryCoverage(1, 0, 1, 0), nobody.Coverage);

            var detailed = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(fixture.DeferredActivityId), CancellationToken.None)).Summary);
            var history = Assert.IsType<LiveSummaryActivityHistory>(detailed.History);
            Assert.Equal(new[] { fixture.FirstMaterialId, fixture.SecondMaterialId, fixture.FirstMaterialId },
                history.MaterialUsages.Items.Select(item => item.MaterialVersionId));
            Assert.Equal(3, history.MaterialUsages.Items.Select(item => item.UsageId).Distinct().Count());
            Assert.Equal("Vježba A", history.MaterialUsages.Items[0].Title);
            Assert.Equal("AdditionalOrReplacementVersion", history.MaterialUsages.Items[1].Classification);
            Assert.False(Assert.Single(history.PlannedMaterials.Items, item => item.MaterialVersionId == fixture.UnusedMaterialId).WasUsed);
            Assert.Equal(3, history.TaskVersions.Items.Count);
            Assert.Collection(history.Transitions.Items, start => Assert.Equal("START", start.Action),
                pause => Assert.Equal("PAUSE", pause.Action), resume => Assert.Equal("RESUME", resume.Action));

            var runtime = new EfActivityRuntimeService(db);
            var corrected = await runtime.CorrectAttemptAsync(teacher.Id, fixture.SessionId, fixture.RetriedAttemptId,
                "A", "Ispravljen unos", Guid.NewGuid(), fixture.Revision, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, corrected.Failure);
            var hiddenAfterCorrection = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(), CancellationToken.None)).Summary);
            Assert.Equal(new LiveSummaryAccuracy("HiddenPendingFeedback"), hiddenAfterCorrection.Accuracy);
            var released = await runtime.ReleaseFeedbackAsync(teacher.Id, fixture.SessionId, fixture.DeferredActivityId,
                Guid.NewGuid(), corrected.Revision!.Value, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, released.Failure);
            var published = Assert.IsType<LiveLessonSummary>((await query.ReadAsync(teacher.Id, fixture.SessionId,
                new(), CancellationToken.None)).Summary);
            Assert.Equal(new LiveSummaryAccuracy("Available", 5, 3, 60m), published.Accuracy);
            Assert.Equal(100m * 2 / 3, Assert.Single(published.Participants.Items, item => item.Name == "Lana Kovač").Accuracy.Percent);
            Assert.Equal(50m, Assert.Single(published.Participants.Items, item => item.Name == "Ivan Marić").Accuracy.Percent);
            Assert.Equal(released.Revision, published.LessonSessionRevision);
            Assert.Equal(released.Revision, await db.LessonSessions.AsNoTracking().Where(item => item.Id == fixture.SessionId)
                .Select(item => item.Revision).SingleAsync());
            Assert.False(await db.StudentAttempts.AsNoTracking().Where(item => item.Id == fixture.RetriedAttemptId)
                .Select(item => item.IsCorrect).SingleAsync());
            Assert.Empty(await db.EvidenceEvents.ToListAsync());
            Assert.Empty(await db.MasteryEstimates.ToListAsync());
            Assert.Equal(LiveLessonSummaryFailure.NotFound,
                (await query.ReadAsync(Guid.NewGuid(), fixture.SessionId, new(), CancellationToken.None)).Failure);
            Assert.Equal(LiveLessonSummaryFailure.NotFound,
                (await query.ReadAsync(teacher.Id, fixture.SessionId, new(Guid.NewGuid()), CancellationToken.None)).Failure);
            Assert.Equal(LiveLessonSummaryFailure.NotFound,
                (await query.ReadAsync(teacher.Id, fixture.SessionId, new(ParticipantId: Guid.NewGuid()), CancellationToken.None)).Failure);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static async Task<SummaryFixture> SetupLiveSummaryFixtureAsync(Plus5DbContext db, UserAccount teacher)
    {
        var grade = new SchoolGrade(Guid.NewGuid(), "G8-104", "8. razred", 8);
        var program = new TeachingProgram(Guid.NewGuid(), teacher.Id, "Engleski", Now);
        var group = new Group(Guid.NewGuid(), teacher.Id, program.Id, grade.Id, "Grupa 10.4", 5, GroupStatus.Active, Now);
        Student CreateStudent(string first, string last) =>
            new(Guid.NewGuid(), teacher.Id, grade.Id, first, last, StudentStatus.Active, Now, program.Id, DeliveryMode.Group);
        var lana = CreateStudent("Lana", "Kovač");
        var ivan = CreateStudent("Ivan", "Marić");
        var iva = CreateStudent("Iva", "Jurić");
        var replacement = CreateStudent("Novi", "Učenik");
        var membership = new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, iva.Id, Now);
        var model = new KnowledgeModel(Guid.NewGuid(), "PHASE104", "V1");
        var area = new KnowledgeArea(Guid.NewGuid(), model, "Grammar", 0);
        var leaf = new KnowledgeComponent(Guid.NewGuid(), model, area, "Tenses", 0);
        db.AddRange(teacher, grade, program, group, lana, ivan, iva, replacement, membership, model, area, leaf,
            new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, lana.Id, Now),
            new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, ivan.Id, Now));
        await db.SaveChangesAsync();
        model.Publish();
        await db.SaveChangesAsync();
        var first = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Vježba A");
        var second = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Vježba B");
        var unused = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Dodatni planirani rad");
        var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, null, group.Id, null, Now);
        var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Vježbati vremena.", Now, 60);
        LessonActivity Plan(int order, string name, int minutes, LessonActivityPurpose purpose) =>
            new(Guid.NewGuid(), version.Id, null, order, name, purpose, minutes);
        var warmup = Plan(0, "Uvod", 5, LessonActivityPurpose.Engagement);
        var deferred = Plan(1, "Odgođena provjera", 20, LessonActivityPurpose.Practice);
        var immediate = Plan(2, "Brza provjera", 10, LessonActivityPurpose.Practice);
        var pending = Plan(3, "Zajednička rasprava", 10, LessonActivityPurpose.Other);
        var skipped = Plan(4, "Dodatni primjer", 5, LessonActivityPurpose.Other);
        db.AddRange(plan, version, warmup, deferred, immediate, pending, skipped,
            new LessonActivityMaterialVersion(deferred.Id, first.MaterialVersionId),
            new LessonActivityMaterialVersion(deferred.Id, unused.MaterialVersionId),
            new LessonActivityMaterialVersion(immediate.Id, second.MaterialVersionId));
        await db.SaveChangesAsync();
        var confirmation = new EfLessonPlanConfirmationService(db);
        var ready = await confirmation.ConfirmAsync(teacher.Id, plan.Id, Convert.ToBase64String(plan.RowVersion),
            Convert.ToBase64String(version.RowVersion), CancellationToken.None);
        Assert.Equal(LessonPlanConfirmationFailure.None, ready.Failure);
        var sessions = new EfLessonSessionService(db);
        var started = await sessions.StartAsync(teacher.Id, plan.Id, version.Id, null, Guid.NewGuid(), CancellationToken.None);
        var runtime = Assert.IsType<LessonSessionView>(started.View);
        var draft = Assert.IsType<LessonPlanConfirmationView>((await confirmation.CreateEditableDraftAsync(teacher.Id, plan.Id,
            Assert.IsType<LessonPlanConfirmationView>(ready.View).PlanRowVersion, CancellationToken.None)).View);
        Assert.Equal(LessonPlanConfirmationFailure.None, (await confirmation.ConfirmAsync(teacher.Id, plan.Id,
            draft.PlanRowVersion, draft.VersionRowVersion, CancellationToken.None)).Failure);
        var activeMembership = await db.GroupMemberships.SingleAsync(item => item.Id == membership.Id);
        activeMembership.End(DateTimeOffset.UtcNow);
        db.Add(new GroupMembership(Guid.NewGuid(), teacher.Id, group.Id, replacement.Id, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        Guid RuntimeId(LessonActivity activity) => Assert.Single(runtime.Activities, item => item.SourceLessonActivityId == activity.Id).Id;
        Guid ParticipantId(Student student) => Assert.Single(runtime.Participants, item => item.StudentId == student.Id).Id;
        var warmupId = RuntimeId(warmup);
        var immediateId = RuntimeId(immediate);
        var deferredId = RuntimeId(deferred);
        var lanaId = ParticipantId(lana);
        var ivanId = ParticipantId(ivan);
        var reordered = await sessions.ReorderTimelineAsync(teacher.Id, runtime.Id, Guid.NewGuid(), runtime.Revision,
            [deferredId, warmupId, immediateId, RuntimeId(pending), RuntimeId(skipped)], CancellationToken.None);
        var revision = Assert.IsType<LessonSessionView>(reordered.View).Revision;
        var service = new EfActivityRuntimeService(db);
        async Task<ActivityRuntimeResult> CommitAsync(Task<ActivityRuntimeResult> command)
        {
            var result = await command;
            Assert.Equal(ActivityRuntimeFailure.None, result.Failure);
            revision = result.Revision!.Value;
            return result;
        }

        Task<ActivityRuntimeResult> TransitionAsync(Guid activity, ActivityTransitionAction action,
            string? mode = null, Guid? material = null, string? reason = null) =>
            CommitAsync(service.TransitionAsync(teacher.Id, runtime.Id, activity, action, mode, material, reason,
                Guid.NewGuid(), revision, CancellationToken.None));
        Task<ActivityRuntimeResult> SubmitAsync(Guid activity, Guid participant, Guid task, string option) =>
            CommitAsync(service.SubmitAttemptAsync(teacher.Id, runtime.Id, activity, participant, task, option,
                Guid.NewGuid(), revision, CancellationToken.None));

        await TransitionAsync(warmupId, ActivityTransitionAction.Start);
        await TransitionAsync(warmupId, ActivityTransitionAction.Complete);
        await TransitionAsync(immediateId, ActivityTransitionAction.Start);
        await SubmitAsync(immediateId, lanaId, second.TaskVersionId, "A");
        await SubmitAsync(immediateId, ivanId, second.TaskVersionId, "B");
        await TransitionAsync(immediateId, ActivityTransitionAction.Partial, reason: "Dovršiti vježbu kasnije.");
        await TransitionAsync(RuntimeId(skipped), ActivityTransitionAction.Skip, reason: "Promjena prioriteta.");
        await CommitAsync(service.AddAdHocAsync(teacher.Id, runtime.Id, "Dodatna rasprava", null, 4,
            null, Guid.NewGuid(), revision, CancellationToken.None));
        await TransitionAsync(deferredId, ActivityTransitionAction.Start, "Deferred", first.MaterialVersionId);
        await SubmitAsync(deferredId, lanaId, first.TaskVersionId, "B");
        var retry = await SubmitAsync(deferredId, lanaId, first.TaskVersionId, "B");
        await TransitionAsync(deferredId, ActivityTransitionAction.Pause);
        await TransitionAsync(deferredId, ActivityTransitionAction.Resume);
        await CommitAsync(service.ChangeMaterialAsync(teacher.Id, runtime.Id, deferredId, second.MaterialVersionId,
            Guid.NewGuid(), revision, CancellationToken.None));
        await SubmitAsync(deferredId, ivanId, second.TaskVersionId, "A");
        await CommitAsync(service.ChangeMaterialAsync(teacher.Id, runtime.Id, deferredId, first.MaterialVersionId,
            Guid.NewGuid(), revision, CancellationToken.None));
        await SubmitAsync(deferredId, lanaId, first.TaskVersionId, "B");
        var archived = await db.Materials.SingleAsync(item => item.CurrentVersionId == first.MaterialVersionId);
        archived.Archive(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync();
        return new(runtime.Id, version.Id, deferredId, immediateId, ParticipantId(iva),
            first.MaterialVersionId, second.MaterialVersionId, unused.MaterialVersionId,
            Assert.IsType<StudentAttemptView>(retry.Attempt).Id, revision);
    }

    private sealed record SummaryFixture(Guid SessionId, Guid BaselineId, Guid DeferredActivityId, Guid ImmediateActivityId,
        Guid NonSubmitterId, Guid FirstMaterialId, Guid SecondMaterialId, Guid UnusedMaterialId, Guid RetriedAttemptId, long Revision);

    private sealed class SummaryClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
