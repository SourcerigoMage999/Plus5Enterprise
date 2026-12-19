using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Evidence;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.Identity;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Api.Tests.LessonSessions;

public sealed partial class LessonSessionRuntimeTests
{
    [LocalSqlFact]
    public async Task LessonHistoryDetailReadsExactGroupExecutionAndOwnsFilteredNeighbors()
    {
        var (options, database) = CreateDatabase();
        var token = CancellationToken.None;
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync(token);
            var teacher = new UserAccount(Guid.NewGuid(), "detail-group@example.test", "DETAIL-GROUP@EXAMPLE.TEST", Now);
            var fixture = await SetupLiveSummaryFixtureAsync(db, teacher);
            var close = await CloseForHistoryAsync(db, teacher.Id, fixture.SessionId);
            var plan = await db.LessonPlans.SingleAsync(token);
            var nextRun = await new EfLessonSessionService(db).StartAsync(teacher.Id, plan.Id, plan.CurrentReadyVersionId!.Value,
                null, Guid.NewGuid(), token);
            var neighborId = Assert.IsType<LessonSessionView>(nextRun.View).Id;
            await CloseForHistoryAsync(db, teacher.Id, neighborId);
            var history = new EfLessonHistoryQuery(db, TimeProvider.System);
            var read = Assert.IsType<LessonHistoryDetail>((await history.ReadDetailAsync(teacher.Id, fixture.SessionId, new(GroupId: plan.GroupId),
                new(ActivityId: fixture.DeferredActivityId), token)).Value);
            Assert.Equal(fixture.BaselineId, read.Summary.BaselinePlanVersionId);
            Assert.NotEqual(plan.CurrentReadyVersionId, read.Summary.BaselinePlanVersionId);
            var usage = read.Summary.History!.MaterialUsages.Items;
            Assert.Equal([fixture.FirstMaterialId, fixture.SecondMaterialId, fixture.FirstMaterialId], usage.Select(item => item.MaterialVersionId));
            Assert.Equal(3, usage.Select(item => item.UsageId).Distinct().Count());
            Assert.Contains(read.Summary.History.TaskVersions.Items, row => row.UsageId == usage[0].UsageId);
            Assert.Equal("HiddenPendingFeedback", read.Summary.Accuracy.Status);
            Assert.Contains(read.Summary.Participants.Items, row => row.Id == fixture.NonSubmitterId && row.SubmissionStatus == "NoSubmission");
            Assert.Equal(neighborId, read.PreviousSessionId);
            Assert.Null(read.NextSessionId);
            Assert.Contains(read.Topics.Items, item => item.Name == "Tenses");
            Assert.Equal("privatna bilješka", read.Notes.Summary);
            Assert.Equal("Ponoviti uvod", read.Notes.FollowUp);
            var hidden = read.Manifest.Items.First(item => !item.FeedbackVisible);
            Assert.Equal("Excluded", hidden.Disposition);
            Assert.Equal("NotApplicable", hidden.CurrentValidity);
            Assert.Null(hidden.ExclusionReason);
            Assert.Null(hidden.EvidenceRootId);
            Assert.DoesNotContain("correctCount", JsonSerializer.Serialize(read.Summary.Accuracy, JsonSerializerOptions.Web), StringComparison.Ordinal);
            Assert.Equal(LessonHistoryFailure.NotFound, (await history.ReadDetailAsync(teacher.Id, fixture.SessionId,
                new(), new(EvidenceAttemptId: hidden.AttemptId), token)).Failure);

            var originalMember = await db.LessonSessionParticipants.AsNoTracking().Where(item => item.Id == fixture.NonSubmitterId)
                .Select(item => item.StudentId).SingleAsync(token);
            var studentRead = Assert.IsType<LessonHistoryDetail>((await history.ReadDetailAsync(teacher.Id, fixture.SessionId,
                new(StudentId: originalMember), new(), token)).Value);
            Assert.Equal(originalMember, studentRead.DossierStudentId);
            Assert.Null(studentRead.PreviousSessionId);
            Assert.Equal(LessonHistoryFailure.NotFound, (await history.ReadDetailAsync(Guid.NewGuid(), fixture.SessionId, new(), new(), token)).Failure);
            Assert.Equal(LessonHistoryFailure.NotFound, (await history.ReadDetailAsync(teacher.Id, fixture.SessionId,
                new(), new(ActivityId: Guid.NewGuid()), token)).Failure);
            var diagnostic = new EfStudentDiagnosticQuery(db, TimeProvider.System);
            var student = (await diagnostic.ReadAsync(teacher.Id, fixture.SessionId, fixture.NonSubmitterId,
                null, 25, null, token)).Page;
            Assert.NotNull(student);
            Assert.DoesNotContain(student.Activities, activity => activity.SubmissionCount != 0);
            Assert.Equal(close.Revision, await db.LessonSessions.AsNoTracking().Where(item => item.Id == fixture.SessionId)
                .Select(item => item.Revision).SingleAsync(token));
            Assert.Empty(await db.EvidenceEvents.ToListAsync(token));
        }
        finally { await DeleteDatabase(options, database); }
    }

    [LocalSqlFact]
    public async Task LessonHistoryDetailPreservesClosureManifestCorrectionAndVoidAudit()
    {
        var (options, database) = CreateDatabase();
        var token = CancellationToken.None;
        try
        {
            await using var db = new Plus5DbContext(options);
            await db.Database.MigrateAsync(token);
            var teacher = new UserAccount(Guid.NewGuid(), "detail-void@example.test", "DETAIL-VOID@EXAMPLE.TEST", Now);
            var fixture = await SeedScheduledClosureAsync(db, teacher);
            var closure = CreateClosure(db);
            var preview = Assert.IsType<LessonClosurePreview>((await closure.PreviewAsync(teacher.Id, fixture.SessionId, 1, token)).Value);
            var skip = await new EfActivityRuntimeService(db).TransitionAsync(teacher.Id, fixture.SessionId, fixture.PendingActivityId,
                ActivityTransitionAction.Skip, null, null, "Nastaviti poslije", Guid.NewGuid(), preview.Revision, token);
            var selected = Assert.Single(preview.Candidates);
            var completed = Assert.IsType<LessonClosureReceipt>((await closure.CompleteAsync(teacher.Id, fixture.SessionId,
                new(Guid.NewGuid(), skip.Revision!.Value, true, "Achieved", true,
                    [new(selected.AttemptId, "IncludeAsEvidence", "MinorAssistance", null)], "Bilješka", "Poteškoća", "Sljedeći korak", "Zadatak"), token)).Value);
            var root = await db.EvidenceEvents.AsNoTracking().SingleAsync(token);
            var correction = await CreateEvidence(db).CorrectAsync(teacher.Id, new EvidenceCorrectionCommand(root.Id,
                root.OccurredAtUtc, "REVIEWED", 2, EvidenceType.Recognition, AssistanceLevel.NotObserved,
                EvidenceContext.Lesson, 0m, [fixture.LeafId]), token);
            Assert.Equal(EvidenceWriteFailure.None, correction.Failure);
            var receipt = await closure.VoidAsync(teacher.Id, fixture.SessionId,
                new(Guid.NewGuid(), completed.Revision, "Povijesna provjera zapisa", true, true), token);
            Assert.Equal(LessonClosureFailure.None, receipt.Failure);
            var count = await db.EvidenceEvents.CountAsync(token);
            var history = new EfLessonHistoryQuery(db, TimeProvider.System);
            var detail = Assert.IsType<LessonHistoryDetail>((await history.ReadDetailAsync(teacher.Id, fixture.SessionId,
                new(Status: "Voided"), new(EvidenceAttemptId: selected.AttemptId), token)).Value);
            Assert.Equal("Voided", detail.Summary.SessionStatus);
            Assert.Equal("Held", detail.CalendarStatus);
            Assert.Equal("Povijesna provjera zapisa", detail.VoidReason);
            Assert.Equal("Zadatak", detail.Notes.HomeworkSuggestion);
            Assert.Equal(["LESSON_COMPLETED", "LESSON_VOIDED"], detail.Audit.Select(item => item.Action));
            Assert.Equal((long)(detail.CompletedAtUtc - detail.StartedAtUtc).TotalSeconds, detail.Summary.Time.ElapsedSeconds);
            var manifest = Assert.Single(detail.Manifest.Items);
            Assert.Equal(root.Id, manifest.EvidenceRootId);
            Assert.Equal("Included", manifest.Disposition);
            Assert.Equal("Invalidated", manifest.CurrentValidity);
            var lineage = detail.EvidenceHistory!.Items;
            Assert.Equal(["Observation", "Correction", "Invalidation"], lineage.Select(item => item.Kind));
            Assert.Equal(root.Id, lineage[1].PredecessorId);
            Assert.Equal(correction.EvidenceEventId, lineage[2].PredecessorId);
            Assert.Equal("LESSON_VOIDED", lineage[2].ReasonCode);
            Assert.Equal(fixture.LeafId, Assert.Single(lineage[0].Targets).Id);
            var diagnostic = new EfStudentDiagnosticQuery(db, TimeProvider.System);
            var individual = (await diagnostic.ReadAsync(teacher.Id, fixture.SessionId, fixture.ParticipantId,
                fixture.CheckId, 25, null, token)).Page;
            var attempt = individual!.Activities.SelectMany(item => item.Segments).SelectMany(item => item.Tasks)
                .SelectMany(item => item.Attempts).Single(item => item.Id == selected.AttemptId);
            Assert.NotEqual(attempt.Original.Option, attempt.Effective.Option);
            Assert.Single(attempt.Corrections);
            Assert.Equal(count, await db.EvidenceEvents.CountAsync(token));
        }
        finally { await DeleteDatabase(options, database); }
    }
}
