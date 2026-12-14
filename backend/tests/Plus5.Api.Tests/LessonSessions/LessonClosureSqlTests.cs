using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Evidence;
using Plus5.Application.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Scheduling;
using Plus5.Domain.Students;
using Plus5.Domain.Teaching;
using Plus5.Infrastructure.Evidence;
using Plus5.Infrastructure.LessonPlanning;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;
using Plus5.Infrastructure.Readiness;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    [LocalSqlFact]
    public async Task LessonClosureAtomicallyCompletesScheduledLessonAndVoidsOnlyItsEffectiveEvidence()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "phase105@example.test", "PHASE105@EXAMPLE.TEST", Now);
            var fixture = await SeedScheduledClosureAsync(db, teacher);
            var id = fixture.SessionId;
            var closure = CreateClosure(db);
            var preview = Assert.IsType<LessonClosurePreview>((await closure.PreviewAsync(teacher.Id, id, 1, CancellationToken.None)).Value);
            var candidate = Assert.Single(preview.Candidates);
            Assert.Equal(fixture.AttemptId, candidate.AttemptId);
            Assert.Equal(1m, candidate.EffectiveScore);
            Assert.Equal("Eligible", candidate.Eligibility);
            Assert.Equal(1, preview.UnresolvedActivities);
            Assert.Equal(LessonClosureFailure.NotFound, (await closure.PreviewAsync(Guid.NewGuid(), id, 1, CancellationToken.None)).Failure);
            var request = new CompleteLessonRequest(Guid.NewGuid(), preview.Revision, true, "PartiallyAchieved", true,
                [new(candidate.AttemptId, "IncludeAsEvidence", "MinorAssistance", null)], "  Završna bilješka  ",
                "Razlikovanje vremena", "Ponoviti u idućem satu", "Dodatna vježba");
            Assert.Equal(LessonClosureFailure.UnresolvedActivities, (await closure.CompleteAsync(teacher.Id, id, request, CancellationToken.None)).Failure);
            var activityService = new EfActivityRuntimeService(db);
            var skipped = await activityService.TransitionAsync(teacher.Id, id, fixture.PendingActivityId,
                ActivityTransitionAction.Skip, null, null, "Nedostatak vremena", Guid.NewGuid(), preview.Revision, CancellationToken.None);
            Assert.Equal(ActivityRuntimeFailure.None, skipped.Failure);
            Assert.Equal(LessonClosureFailure.StaleRevision, (await closure.CompleteAsync(teacher.Id, id, request, CancellationToken.None)).Failure);
            request = request with { ExpectedRevision = skipped.Revision!.Value };
            Assert.Equal(LessonClosureFailure.NotFound, (await closure.CompleteAsync(teacher.Id, id, request with
            {
                EvidenceChoices = [new(Guid.NewGuid(), "IncludeAsEvidence", "NotObserved", null)],
            }, CancellationToken.None)).Failure);

            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER [dbo].[TR_Test_LessonClosureRollback] ON [dbo].[LessonSessionOperations] AFTER INSERT
                AS
                BEGIN
                    IF EXISTS (SELECT 1 FROM inserted WHERE OperationType = 10)
                        THROW 52098, 'Force lesson closure after Evidence, projections and calendar writes.', 1;
                END
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => closure.CompleteAsync(teacher.Id, id, request, CancellationToken.None));
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER [dbo].[TR_Test_LessonClosureRollback]");
            Assert.Empty(await db.EvidenceEvents.AsNoTracking().ToListAsync());
            Assert.Empty(await db.MasteryEstimates.AsNoTracking().ToListAsync());
            Assert.Empty(await db.LessonClosures.AsNoTracking().ToListAsync());
            Assert.Equal(SessionStatus.InProgress, await db.Sessions.Select(item => item.Status).SingleAsync());
            Assert.Equal(request.ExpectedRevision, await db.LessonSessions.Select(item => item.Revision).SingleAsync());

            async Task<LessonClosureResult<LessonClosureReceipt>> CloseAsync()
            {
                await using var caller = new Plus5DbContext(options);
                return await CreateClosure(caller).CompleteAsync(teacher.Id, id, request, CancellationToken.None);
            }
            var results = await Task.WhenAll(CloseAsync(), CloseAsync());
            var completed = Assert.IsType<LessonClosureReceipt>(results[0].Value);
            Assert.Equal(results[0], results[1]);
            Assert.Equal("Completed", completed.Status);
            Assert.Equal(results[0], await closure.CompleteAsync(teacher.Id, id, request with { ClosureSummary = "Završna bilješka" }, CancellationToken.None));
            Assert.Equal(LessonClosureFailure.OperationMismatch, (await closure.CompleteAsync(teacher.Id, id,
                request with { ClosureSummary = "Drugo" }, CancellationToken.None)).Failure);
            Assert.Equal(LessonClosureFailure.Terminal, (await closure.CompleteAsync(teacher.Id, id,
                request with { OperationId = Guid.NewGuid() }, CancellationToken.None)).Failure);
            var calendar = await db.Sessions.AsNoTracking().SingleAsync();
            Assert.Equal(SessionStatus.Held, calendar.Status);
            Assert.Equal(fixture.StartsAt, calendar.StartsAtUtc);
            Assert.Equal(fixture.EndsAt, calendar.EndsAtUtc);
            Assert.Equal(1, await db.Sessions.CountAsync());
            Assert.Equal(ActivityRuntimeFailure.InvalidLifecycle, (await activityService.SubmitAttemptAsync(teacher.Id, id,
                fixture.CheckId, fixture.ParticipantId, fixture.TaskId, "B", Guid.NewGuid(), completed.Revision, CancellationToken.None)).Failure);
            var record = Assert.IsType<LessonClosureRecord>((await closure.RecordAsync(teacher.Id, id, 1, CancellationToken.None)).Value);
            Assert.Equal("Završna bilješka", record.ClosureSummary);
            Assert.Equal("Dodatna vježba", record.HomeworkSuggestionText);
            var root = await db.EvidenceEvents.AsNoTracking().SingleAsync();
            Assert.Equal(root.Id, Assert.Single(record.EvidenceManifest).EvidenceRootId);
            Assert.Equal(fixture.AttemptId, root.SourceId);
            Assert.Equal(1m, root.PerformanceScore);
            Assert.Equal(1, await db.MasteryEstimates.Where(item => item.KnowledgeComponentId == fixture.LeafId)
                .Select(item => item.EvidenceCount).SingleAsync());

            var emission = CreateEvidence(db);
            var corrected = await emission.CorrectAsync(teacher.Id, new EvidenceCorrectionCommand(root.Id,
                root.OccurredAtUtc, "REVIEWED", 2, EvidenceType.Recognition, AssistanceLevel.NotObserved,
                EvidenceContext.Lesson, 0m, [fixture.LeafId]), CancellationToken.None);
            var other = await emission.RecordObservationAsync(teacher.Id, new EvidenceObservationCommand(fixture.StudentId,
                "OTHER_LESSON", Guid.NewGuid(), root.OccurredAtUtc, 2, EvidenceType.Recognition, AssistanceLevel.NotObserved,
                EvidenceContext.Lesson, 1m, [fixture.LeafId]), CancellationToken.None);
            Assert.Equal(EvidenceWriteFailure.None, corrected.Failure);
            Assert.Equal(EvidenceWriteFailure.None, other.Failure);
            var voidRequest = new VoidLessonRequest(Guid.NewGuid(), completed.Revision, "Potrebna revizija dokumentacije", true, true);
            var voided = await closure.VoidAsync(teacher.Id, id, voidRequest, CancellationToken.None);
            Assert.Equal("Voided", Assert.IsType<LessonClosureReceipt>(voided.Value).Status);
            Assert.Equal(voided, await closure.VoidAsync(teacher.Id, id, voidRequest, CancellationToken.None));
            Assert.Equal(results[0], await closure.CompleteAsync(teacher.Id, id, request, CancellationToken.None));
            var invalidation = await db.EvidenceEvents.AsNoTracking().SingleAsync(item => item.Kind == EvidenceEventKind.Invalidation);
            Assert.Equal(corrected.EvidenceEventId, invalidation.SupersedesEvidenceEventId);
            Assert.Equal("LESSON_VOIDED", invalidation.ReasonCode);
            Assert.Equal(4, await db.EvidenceEvents.CountAsync());
            Assert.Equal(SessionStatus.Held, await db.Sessions.Select(item => item.Status).SingleAsync());
            Assert.Equal(1, await db.MasteryEstimates.Where(item => item.KnowledgeComponentId == fixture.LeafId)
                .Select(item => item.EvidenceCount).SingleAsync());
            Assert.Equal(2, await db.StudentAttempts.CountAsync());
            Assert.Equal(1, await db.StudentAttemptCorrections.CountAsync());
            Assert.Equal(2, await db.LessonSessionAuditEvents.CountAsync(item => item.Action == "LESSON_COMPLETED" || item.Action == "LESSON_VOIDED"));
            var voidRecord = Assert.IsType<LessonClosureRecord>((await closure.RecordAsync(teacher.Id, id, 1, CancellationToken.None)).Value);
            Assert.Equal("Voided", voidRecord.Status);
            Assert.Equal(record.CompletedAtUtc, voidRecord.CompletedAtUtc);
            Assert.Equal(voidRequest.VoidReason, voidRecord.VoidReason);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    [LocalSqlFact]
    public async Task LessonClosureExcludesUnpublishedDeferredWithoutLeakingOrCreatingCalendarRows()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync();
            var teacher = new UserAccount(Guid.NewGuid(), "closuregroup@example.test", "CLOSUREGROUP@EXAMPLE.TEST", Now);
            var fixture = await SetupLiveSummaryFixtureAsync(db, teacher);
            var closure = CreateClosure(db);
            var revision = fixture.Revision;
            var runtime = new EfActivityRuntimeService(db);
            var view = Assert.IsType<LessonSessionView>((await new EfLessonSessionService(db)
                .GetAsync(teacher.Id, fixture.SessionId, CancellationToken.None)).View);
            foreach (var activity in view.Activities.Where(item => item.Status is "Pending" or "InProgress"))
            {
                var result = await runtime.TransitionAsync(teacher.Id, fixture.SessionId, activity.Id,
                    activity.Status == "Pending" ? ActivityTransitionAction.Skip : ActivityTransitionAction.Partial,
                    null, null, "Nastaviti poslije", Guid.NewGuid(), revision, CancellationToken.None);
                Assert.Equal(ActivityRuntimeFailure.None, result.Failure);
                revision = result.Revision!.Value;
            }
            var preview = Assert.IsType<LessonClosurePreview>((await closure.PreviewAsync(teacher.Id,
                fixture.SessionId, 1, CancellationToken.None)).Value);
            Assert.Equal(3, preview.UnpublishedDeferredCandidates);
            Assert.Equal(5, preview.CandidateCount);
            Assert.All(preview.Candidates.Where(item => item.Eligibility == "DeferredPending"), item => Assert.Null(item.EffectiveScore));
            var hidden = preview.Candidates.First(item => item.Eligibility == "DeferredPending");
            var json = JsonSerializer.Serialize(hidden, JsonSerializerOptions.Web);
            Assert.DoesNotContain("effectiveScore", json, StringComparison.Ordinal);
            Assert.DoesNotContain("selectedOption", json, StringComparison.OrdinalIgnoreCase);
            var request = new CompleteLessonRequest(Guid.NewGuid(), revision, true, "InsufficientlyAssessed", true,
                [new(hidden.AttemptId, "IncludeAsEvidence", "NotObserved", null)], null, null, null, null);
            Assert.Equal(LessonClosureFailure.EvidenceIneligible,
                (await closure.CompleteAsync(teacher.Id, fixture.SessionId, request, CancellationToken.None)).Failure);
            Assert.Equal(LessonClosureFailure.Invalid, (await closure.CompleteAsync(teacher.Id, fixture.SessionId,
                request with { EvidenceChoices = [], ExcludeUnselected = false }, CancellationToken.None)).Failure);
            var finished = await closure.CompleteAsync(teacher.Id, fixture.SessionId, request with { EvidenceChoices = [] }, CancellationToken.None);
            Assert.Equal(LessonClosureFailure.None, finished.Failure);
            Assert.Empty(await db.Sessions.ToListAsync());
            Assert.Empty(await db.EvidenceEvents.ToListAsync());
            Assert.Empty(await db.MasteryEstimates.ToListAsync());
            Assert.Equal(5, await db.LessonClosureDispositions.CountAsync(item => item.EvidenceRootId == null));
            Assert.Null(await db.LessonSessionActivities.Where(item => item.Id == fixture.DeferredActivityId)
                .Select(item => item.FeedbackReleasedAtUtc).SingleAsync());
            var diagnostic = await new EfStudentDiagnosticQuery(db, TimeProvider.System).ReadAsync(teacher.Id,
                fixture.SessionId, hidden.ParticipantId, fixture.DeferredActivityId, 25, null, CancellationToken.None);
            Assert.Equal("Completed", diagnostic.Page?.SessionStatus);
            Assert.False(Assert.Single(diagnostic.Page!.Activities).FeedbackVisible);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static async Task<ScheduledClosureFixture> SeedScheduledClosureAsync(Plus5DbContext db, UserAccount teacher)
    {
        var grade = new SchoolGrade(Guid.NewGuid(), "G8-105", "8. razred", 8);
        var student = new Student(Guid.NewGuid(), teacher.Id, grade.Id, "Lana", "Kovač", StudentStatus.Active, Now);
        var model = new KnowledgeModel(Guid.NewGuid(), "PHASE105", "V1");
        var area = new KnowledgeArea(Guid.NewGuid(), model, "Grammar", 0);
        var leaf = new KnowledgeComponent(Guid.NewGuid(), model, area, "Vremena", 0);
        var calendar = new Session(Guid.NewGuid(), teacher.Id, DeliveryMode.Individual, student.Id,
            Now, Now.AddMinutes(45), "Europe/Zagreb", Now, onlineMeetingUrl: "https://example.test/lesson");
        db.AddRange(teacher, grade, student, model, area, leaf, calendar);
        await db.SaveChangesAsync();
        model.Publish();
        await db.SaveChangesAsync();
        var material = await AddQuickCheckMaterialAsync(db, teacher.Id, model, leaf, "Provjera vremena");
        var plan = new LessonPlan(Guid.NewGuid(), teacher.Id, student.Id, null, null, Now);
        var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Primijeniti pravila za glagolska vremena.", Now, 45);
        var check = new LessonActivity(Guid.NewGuid(), version.Id, null, 0, "Brza provjera", LessonActivityPurpose.Practice, 25);
        var pending = new LessonActivity(Guid.NewGuid(), version.Id, null, 1, "Rasprava", LessonActivityPurpose.Other, 20);
        db.AddRange(plan, version, check, pending, new LessonActivityMaterialVersion(check.Id, material.MaterialVersionId));
        await db.SaveChangesAsync();
        var ready = await new EfLessonPlanConfirmationService(db).ConfirmAsync(teacher.Id, plan.Id,
            Convert.ToBase64String(plan.RowVersion), Convert.ToBase64String(version.RowVersion), CancellationToken.None);
        Assert.Equal(LessonPlanConfirmationFailure.None, ready.Failure);
        var started = await new EfLessonSessionService(db).StartAsync(teacher.Id, plan.Id, version.Id,
            calendar.Id, Guid.NewGuid(), CancellationToken.None);
        var view = Assert.IsType<LessonSessionView>(started.View);
        var runtime = new EfActivityRuntimeService(db);
        var checkId = Assert.Single(view.Activities, item => item.SourceLessonActivityId == check.Id).Id;
        var participant = Assert.Single(view.Participants).Id;
        Assert.Equal(ActivityRuntimeFailure.None, (await runtime.TransitionAsync(teacher.Id, view.Id, checkId,
            ActivityTransitionAction.Start, null, null, null, Guid.NewGuid(), 1, CancellationToken.None)).Failure);
        Assert.Equal(ActivityRuntimeFailure.None, (await runtime.SubmitAttemptAsync(teacher.Id, view.Id, checkId,
            participant, material.TaskVersionId, "B", Guid.NewGuid(), 2, CancellationToken.None)).Failure);
        var second = await runtime.SubmitAttemptAsync(teacher.Id, view.Id, checkId, participant, material.TaskVersionId,
            "B", Guid.NewGuid(), 3, CancellationToken.None);
        Assert.Equal(ActivityRuntimeFailure.None, second.Failure);
        var attemptId = Assert.IsType<StudentAttemptView>(second.Attempt).Id;
        Assert.Equal(ActivityRuntimeFailure.None, (await runtime.CorrectAttemptAsync(teacher.Id, view.Id, attemptId,
            "A", "Ispravljen unos", Guid.NewGuid(), 4, CancellationToken.None)).Failure);
        Assert.Equal(ActivityRuntimeFailure.None, (await runtime.TransitionAsync(teacher.Id, view.Id, checkId,
            ActivityTransitionAction.Partial, null, null, "Ostala rasprava", Guid.NewGuid(), 5, CancellationToken.None)).Failure);
        return new(view.Id, calendar.StartsAtUtc, calendar.EndsAtUtc, checkId,
            Assert.Single(view.Activities, item => item.SourceLessonActivityId == pending.Id).Id,
            participant, student.Id, leaf.Id, attemptId, material.TaskVersionId);
    }

    private static EfEvidenceEmissionService CreateEvidence(Plus5DbContext db) =>
        new(db, TimeProvider.System, new EfMasteryReadinessProjectionService(db, TimeProvider.System));

    private static EfLessonClosureService CreateClosure(Plus5DbContext db) => new(db, TimeProvider.System, CreateEvidence(db));

    private sealed record ScheduledClosureFixture(Guid SessionId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, Guid CheckId,
        Guid PendingActivityId, Guid ParticipantId, Guid StudentId, Guid LeafId, Guid AttemptId, Guid TaskId);
}
