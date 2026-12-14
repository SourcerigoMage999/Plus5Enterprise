using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Evidence;
using Plus5.Application.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Readiness;
using Plus5.Infrastructure.LessonPlanning;
using Plus5.Infrastructure.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Api.Tests.Evidence;

public sealed partial class EvidenceEventSqlTests
{
    private const string CallerSourceKind = "LESSON_QUICK_CHECK_ATTEMPT";
    private const string ForcedRollback = "Force caller failure after evidence, projections and ledger were saved.";

    [LocalSqlFact]
    public async Task CallerOwnedEvidenceRollsBackOrCommitsWithProjectionsAndLedger()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            var (fixture, sessionId) = await SeedEvidenceCallerAsync(options);
            var intent = new CallerIntent(Guid.NewGuid(), 1, Guid.NewGuid());

            await using (var context = new Plus5DbContext(options))
            await using (var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted))
            {
                var service = CreateService(context);
                await Assert.ThrowsAsync<InvalidOperationException>(() => service.RecordObservationInTransactionAsync(
                    transaction, fixture.OwnerId, Observation(fixture, intent), CancellationToken.None));
                await using var otherContext = new Plus5DbContext(options);
                await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(otherContext).InvalidateInTransactionAsync(
                    transaction, fixture.OwnerId, new(Guid.NewGuid(), "LESSON_VOIDED"), CancellationToken.None));
            }

            await using (var batch = new Plus5DbContext(options))
            await using (var transaction = await batch.Database.BeginTransactionAsync(IsolationLevel.Serializable))
            {
                var service = CreateService(batch);
                var first = await service.RecordObservationInTransactionAsync(transaction, fixture.OwnerId,
                    Observation(fixture, intent), CancellationToken.None);
                var second = await service.RecordObservationInTransactionAsync(transaction, fixture.OwnerId,
                    Observation(fixture, intent with { SourceId = Guid.NewGuid() }), CancellationToken.None);
                Assert.Equal(EvidenceWriteFailure.None, first.Failure);
                Assert.Equal(EvidenceWriteFailure.None, second.Failure);
                await AssertCallerProjectionAsync(batch, fixture, 2, 0.75m);

                var removedFirst = await service.InvalidateInTransactionAsync(transaction, fixture.OwnerId,
                    new(Assert.IsType<Guid>(first.EvidenceEventId), "LESSON_VOIDED"), CancellationToken.None);
                Assert.Equal(EvidenceWriteFailure.None, removedFirst.Failure);
                await AssertCallerProjectionAsync(batch, fixture, 1, 0.75m);
                var removedSecond = await service.InvalidateInTransactionAsync(transaction, fixture.OwnerId,
                    new(Assert.IsType<Guid>(second.EvidenceEventId), "LESSON_VOIDED"), CancellationToken.None);
                Assert.Equal(EvidenceWriteFailure.None, removedSecond.Failure);
                await AssertCallerProjectionAsync(batch, fixture, 0, null);
                await transaction.RollbackAsync();
            }

            var forced = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                RunEvidenceCallerAsync(options, fixture, sessionId, intent, forceRollback: true));
            Assert.Equal(ForcedRollback, forced.Message);
            await using (var rolledBack = new Plus5DbContext(options))
            {
                Assert.Empty(await rolledBack.EvidenceEvents.ToListAsync());
                Assert.Empty(await rolledBack.EvidenceEventKnowledgeComponents.ToListAsync());
                Assert.Empty(await rolledBack.MasteryEstimates.ToListAsync());
                Assert.Empty(await rolledBack.KnowledgeAreaReadinessEstimates.ToListAsync());
                Assert.False(await rolledBack.LessonSessionOperations.AnyAsync(row => row.OperationId == intent.OperationId));
                Assert.Equal(1, await SessionRevisionAsync(rolledBack, sessionId));
            }

            var committed = await RunEvidenceCallerAsync(options, fixture, sessionId, intent);
            Assert.Equal(EvidenceWriteFailure.None, committed.Failure);
            var rootId = Assert.IsType<Guid>(committed.EvidenceId);
            Guid correctionId;
            await using (var visible = new Plus5DbContext(options))
            {
                Assert.Equal(rootId, (await visible.EvidenceEvents.AsNoTracking().SingleAsync()).Id);
                Assert.Single(await visible.EvidenceEventKnowledgeComponents.ToListAsync());
                await AssertCallerProjectionAsync(visible, fixture, 1, 0.75m);
                Assert.Equal(2, await SessionRevisionAsync(visible, sessionId));
                var correction = await CreateService(visible).CorrectAsync(fixture.OwnerId,
                    new(rootId, Now.AddMinutes(-14), "REVIEWED", 2, EvidenceType.Application,
                        AssistanceLevel.NotObserved, EvidenceContext.Lesson, 0.25m, [fixture.LeafId]),
                    CancellationToken.None);
                Assert.Equal(EvidenceWriteFailure.None, correction.Failure);
                correctionId = Assert.IsType<Guid>(correction.EvidenceEventId);
            }

            var voidIntent = new CallerIntent(Guid.NewGuid(), 2, intent.SourceId, correctionId);
            forced = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                RunEvidenceCallerAsync(options, fixture, sessionId, voidIntent, forceRollback: true));
            Assert.Equal(ForcedRollback, forced.Message);
            await using (var preserved = new Plus5DbContext(options))
            {
                Assert.Equal(2, await preserved.EvidenceEvents.CountAsync());
                await AssertCallerProjectionAsync(preserved, fixture, 1, 0.25m);
                Assert.Equal(2, await SessionRevisionAsync(preserved, sessionId));
                Assert.False(await preserved.LessonSessionOperations.AnyAsync(row => row.OperationId == voidIntent.OperationId));
            }

            var invalidated = await RunEvidenceCallerAsync(options, fixture, sessionId, voidIntent);
            Assert.Equal(EvidenceWriteFailure.None, invalidated.Failure);
            var voidReplay = await RunEvidenceCallerAsync(options, fixture, sessionId, voidIntent);
            Assert.Equal(invalidated, voidReplay);
            var duplicateVoid = await RunEvidenceCallerAsync(options, fixture, sessionId,
                voidIntent with { OperationId = Guid.NewGuid(), ExpectedRevision = 3 });
            Assert.Equal(EvidenceWriteFailure.Conflict, duplicateVoid.Failure);
            await using var complete = new Plus5DbContext(options);
            var invalidation = await complete.EvidenceEvents.AsNoTracking()
                .SingleAsync(row => row.Kind == EvidenceEventKind.Invalidation);
            Assert.Equal(invalidated.EvidenceId, invalidation.Id);
            Assert.Equal(correctionId, invalidation.SupersedesEvidenceEventId);
            Assert.Equal("LESSON_VOIDED", invalidation.ReasonCode);
            Assert.Equal(3, await complete.EvidenceEvents.CountAsync());
            Assert.Equal(2, await complete.EvidenceEventKnowledgeComponents.CountAsync());
            await AssertCallerProjectionAsync(complete, fixture, 0, null);
            Assert.Equal(3, await SessionRevisionAsync(complete, sessionId));
            Assert.Equal(3, await complete.LessonSessionOperations.CountAsync(row => row.LessonSessionId == sessionId));
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    [LocalSqlFact]
    public async Task CallerOwnedEvidenceUsesCommittedOperationForConcurrentReplay()
    {
        var (options, databaseName) = CreateDatabase();
        try
        {
            var (fixture, sessionId) = await SeedEvidenceCallerAsync(options);
            var intent = new CallerIntent(Guid.NewGuid(), 1, Guid.NewGuid());
            var contenders = await Task.WhenAll(RunEvidenceCallerAsync(options, fixture, sessionId, intent),
                RunEvidenceCallerAsync(options, fixture, sessionId, intent));
            Assert.Equal(EvidenceWriteFailure.None, contenders[0].Failure);
            Assert.Equal(contenders[0], contenders[1]);
            Assert.Equal(contenders[0], await RunEvidenceCallerAsync(options, fixture, sessionId, intent));
            var mismatch = await RunEvidenceCallerAsync(options, fixture, sessionId, intent with { Score = 0.20m });
            Assert.Equal(EvidenceWriteFailure.Conflict, mismatch.Failure);
            var stale = await RunEvidenceCallerAsync(options, fixture, sessionId,
                intent with { OperationId = Guid.NewGuid() });
            Assert.Equal(EvidenceWriteFailure.Conflict, stale.Failure);
            var repeatedSource = await RunEvidenceCallerAsync(options, fixture, sessionId,
                intent with { OperationId = Guid.NewGuid(), ExpectedRevision = 2 });
            Assert.Equal(EvidenceWriteFailure.DuplicateSource, repeatedSource.Failure);

            await using var verify = new Plus5DbContext(options);
            Assert.Equal(contenders[0].EvidenceId, (await verify.EvidenceEvents.AsNoTracking().SingleAsync()).Id);
            Assert.Equal(2, await SessionRevisionAsync(verify, sessionId));
            Assert.Equal(2, await verify.LessonSessionOperations.CountAsync(row => row.LessonSessionId == sessionId));
            await AssertCallerProjectionAsync(verify, fixture, 1, 0.75m);
        }
        finally { await DeleteDatabase(options, databaseName); }
    }

    private static async Task<(EvidenceFixture Fixture, Guid SessionId)> SeedEvidenceCallerAsync(
        DbContextOptions<Plus5DbContext> options)
    {
        await using var db = new Plus5DbContext(options);
        await db.Database.MigrateAsync();
        var fixture = await SeedAsync(db, publishModel: true);
        var plan = new LessonPlan(Guid.NewGuid(), fixture.OwnerId, fixture.StudentId, null, null, Now);
        var version = new LessonPlanVersion(Guid.NewGuid(), plan.Id, 1, "Review the lesson.", Now, 45);
        db.AddRange(plan, version, new LessonActivity(Guid.NewGuid(), version.Id, null, 0, "Practice",
            LessonActivityPurpose.Practice, 45));
        await db.SaveChangesAsync();
        var confirmation = await new EfLessonPlanConfirmationService(db).ConfirmAsync(fixture.OwnerId, plan.Id,
            Convert.ToBase64String(plan.RowVersion), Convert.ToBase64String(version.RowVersion), CancellationToken.None);
        Assert.Equal(LessonPlanConfirmationFailure.None, confirmation.Failure);
        var start = await new EfLessonSessionService(db).StartAsync(fixture.OwnerId, plan.Id, version.Id,
            null, Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(LessonSessionFailure.None, start.Failure);
        return (fixture, Assert.IsType<LessonSessionView>(start.View).Id);
    }

    // Test caller writes a one-activity, no-op reorder to the existing ledger.
    // The fixture exercises the transaction boundary without a production Complete or Void command.
    private static async Task<CallerResult> RunEvidenceCallerAsync(DbContextOptions<Plus5DbContext> options,
        EvidenceFixture fixture, Guid sessionId, CallerIntent intent, bool forceRollback = false)
    {
        await using var db = new Plus5DbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var resource = $"LessonSessionMutation:{sessionId:D}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock {resource}, 'Exclusive', 'Transaction', 10000;
            IF @result < 0 THROW 51505, 'Test caller could not acquire the lesson lock.', 1;
            """);
        var session = await db.LessonSessions.SingleAsync(row => row.Id == sessionId && row.TeacherAccountId == fixture.OwnerId);
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant(
            $"{intent.ExpectedRevision}|{intent.SourceId:D}|{intent.PredecessorId:D}|{intent.Score}"))));
        var prior = await db.LessonSessionOperations.AsNoTracking().SingleOrDefaultAsync(row =>
            row.TeacherAccountId == fixture.OwnerId && row.OperationId == intent.OperationId);
        if (prior is not null)
        {
            if (prior.LessonSessionId != sessionId || prior.OperationType != LessonSessionOperationType.ReorderTimeline
                || !string.Equals(prior.RequestHash, fingerprint, StringComparison.Ordinal))
            {
                return new(EvidenceWriteFailure.Conflict);
            }

            var recorded = await db.EvidenceEvents.AsNoTracking().SingleAsync(row => row.StudentId == fixture.StudentId
                && row.SourceKind == CallerSourceKind && row.SourceId == intent.SourceId
                && row.SupersedesEvidenceEventId == intent.PredecessorId);
            return new(EvidenceWriteFailure.None, recorded.Id, prior.AppliedRevision);
        }

        if (session.Revision != intent.ExpectedRevision)
        {
            return new(EvidenceWriteFailure.Conflict);
        }

        var service = CreateService(db);
        var write = intent.PredecessorId is { } predecessor
            ? await service.InvalidateInTransactionAsync(transaction, fixture.OwnerId,
                new(predecessor, "LESSON_VOIDED"), CancellationToken.None)
            : await service.RecordObservationInTransactionAsync(transaction, fixture.OwnerId,
                Observation(fixture, intent), CancellationToken.None);
        if (write.Failure != EvidenceWriteFailure.None)
        {
            return new(write.Failure);
        }

        Assert.Same(transaction, db.Database.CurrentTransaction);
        var commitAt = DateTimeOffset.UtcNow;
        session.CommitMutation(intent.ExpectedRevision, commitAt);
        db.Add(new LessonSessionOperation(Guid.NewGuid(), fixture.OwnerId, sessionId,
            intent.OperationId, LessonSessionOperationType.ReorderTimeline, fingerprint,
            intent.ExpectedRevision, session.Revision, commitAt));
        await db.SaveChangesAsync();
        await AssertCallerProjectionAsync(db, fixture, intent.PredecessorId.HasValue ? 0 : 1,
            intent.PredecessorId.HasValue ? null : intent.Score);
        if (forceRollback)
        {
            throw new InvalidOperationException(ForcedRollback);
        }

        await transaction.CommitAsync();
        return new(EvidenceWriteFailure.None, write.EvidenceEventId, session.Revision);
    }

    private static EvidenceObservationCommand Observation(EvidenceFixture fixture, CallerIntent intent) =>
        new(fixture.StudentId, CallerSourceKind, intent.SourceId, Now.AddMinutes(-15), 2,
            EvidenceType.Application, AssistanceLevel.NotObserved, EvidenceContext.Lesson, intent.Score, [fixture.LeafId]);

    private static Task<long> SessionRevisionAsync(Plus5DbContext db, Guid id) =>
        db.LessonSessions.AsNoTracking().Where(row => row.Id == id).Select(row => row.Revision).SingleAsync();

    private static async Task AssertCallerProjectionAsync(Plus5DbContext db, EvidenceFixture fixture,
        int evidenceCount, decimal? score)
    {
        var estimate = await db.MasteryEstimates.AsNoTracking().SingleAsync(row =>
            row.StudentId == fixture.StudentId && row.KnowledgeComponentId == fixture.LeafId);
        var area = await db.KnowledgeAreaReadinessEstimates.AsNoTracking().SingleAsync(row => row.StudentId == fixture.StudentId);
        Assert.Equal(evidenceCount, estimate.EvidenceCount);
        Assert.Equal(evidenceCount, area.EvidenceCount);
        Assert.Equal(score, estimate.Score);
        Assert.Equal(score, area.Score);
        Assert.Equal(MasteryReadinessCalculator.AlgorithmVersion, estimate.AlgorithmVersion);
    }

    private sealed record CallerIntent(Guid OperationId, long ExpectedRevision, Guid SourceId,
        Guid? PredecessorId = null, decimal Score = 0.75m);
    private sealed record CallerResult(EvidenceWriteFailure Failure, Guid? EvidenceId = null, long? Revision = null);
}
