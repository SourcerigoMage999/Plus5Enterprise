using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Plus5.Application.Evidence;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Scheduling;
using Plus5.Infrastructure.Evidence;
using Plus5.Infrastructure.Persistence;
using Result = Plus5.Application.LessonSessions.LessonClosureResult<Plus5.Application.LessonSessions.LessonClosureReceipt>;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonClosureService(Plus5DbContext db, TimeProvider clock, EfEvidenceEmissionService evidence)
    : ILessonClosureService
{
    private const string SourceKind = "LESSON_QUICK_CHECK_ATTEMPT";
    private const int PageSize = 25;
    private const int MaxChoices = 2000;

    public Task<Result> CompleteAsync(Guid teacherId, Guid sessionId, CompleteLessonRequest request, CancellationToken token)
    {
        if (!request.Confirmed || !TryEnum(request.GoalOutcome, out LessonGoalOutcome goal)
            || request.EvidenceChoices is not { Count: <= MaxChoices }
            || !TryText(request.ClosureSummary, LessonClosure.SummaryLimit, out var summary)
            || !TryText(request.ObservedDifficulties, LessonClosure.NoteLimit, out var difficulties)
            || !TryText(request.FollowUpText, LessonClosure.NoteLimit, out var followUp)
            || !TryText(request.HomeworkSuggestionText, LessonClosure.NoteLimit, out var homework))
            return Task.FromResult(new Result(LessonClosureFailure.Invalid));

        var choices = new Dictionary<Guid, NormalizedChoice>();
        foreach (var choice in request.EvidenceChoices)
        {
            if (choice is null || choice.AttemptId == Guid.Empty || !TryChoice(choice, out var normalized)
                || !choices.TryAdd(choice.AttemptId, normalized))
                return Task.FromResult(new Result(LessonClosureFailure.Invalid));
        }

        var closure = new LessonClosure(sessionId, goal, summary, difficulties, followUp, homework);
        var fingerprint = Fingerprint(new
        {
            request.ExpectedRevision, goal, summary, difficulties, followUp, homework, request.ExcludeUnselected,
            Choices = choices.OrderBy(item => item.Key).ToArray(),
        });
        return ApplyAsync(teacherId, sessionId, request.OperationId, request.ExpectedRevision, LessonSessionOperationType.Complete,
            fingerprint, (session, transaction) => CompleteCoreAsync(session, transaction, closure, choices,
                request.ExcludeUnselected, token), token);
    }

    public Task<Result> VoidAsync(Guid teacherId, Guid sessionId, VoidLessonRequest request, CancellationToken token)
    {
        if (!request.Confirmed || !request.ConfirmedEvidenceInvalidation
            || !TryText(request.VoidReason, LessonSession.VoidReasonMaxLength, out var reason) || reason is not { Length: >= 10 })
            return Task.FromResult(new Result(LessonClosureFailure.Invalid));

        return ApplyAsync(teacherId, sessionId, request.OperationId, request.ExpectedRevision, LessonSessionOperationType.VoidCompleted,
            Fingerprint(new { request.ExpectedRevision, reason }),
            (session, transaction) => VoidCoreAsync(session, transaction, reason, token), token);
    }

    private async Task<Result> ApplyAsync(Guid teacherId, Guid sessionId, Guid operationId, long revision,
        LessonSessionOperationType type, string fingerprint,
        Func<LessonSession, IDbContextTransaction, Task<LessonClosureFailure>> apply, CancellationToken token)
    {
        if (teacherId == Guid.Empty || sessionId == Guid.Empty || operationId == Guid.Empty || revision <= 0)
            return new(LessonClosureFailure.Invalid);

        try
        {
            var owned = Owned(teacherId, sessionId);
            if (!await owned.AsNoTracking().AnyAsync(token)) return new(LessonClosureFailure.NotFound);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            await AcquireAsync($"LessonSessionOperation:{teacherId:D}:{operationId:D}", false, token);
            await AcquireAsync($"LessonSessionMutation:{sessionId:D}", false, token);
            var session = await owned.SingleOrDefaultAsync(token);
            if (session is null) return new(LessonClosureFailure.NotFound);
            var prior = await db.LessonSessionOperations.AsNoTracking()
                .SingleOrDefaultAsync(item => item.TeacherAccountId == teacherId && item.OperationId == operationId, token);
            if (prior is not null)
                return prior.LessonSessionId == sessionId && prior.OperationType == type
                    && string.Equals(prior.RequestHash, fingerprint, StringComparison.Ordinal)
                    ? new(LessonClosureFailure.None, Receipt(prior)) : new(LessonClosureFailure.OperationMismatch);

            var required = type == LessonSessionOperationType.Complete ? LessonSessionStatus.InProgress : LessonSessionStatus.Completed;
            if (session.Status != required) return new(LessonClosureFailure.Terminal);
            if (session.Revision != revision) return new(LessonClosureFailure.StaleRevision);
            var failure = await apply(session, transaction);
            if (failure != LessonClosureFailure.None) return new(failure);

            var at = session.LastCommittedAtUtc;
            var operation = new LessonSessionOperation(Guid.NewGuid(), teacherId, sessionId, operationId, type, fingerprint,
                revision, session.Revision, at);
            db.Add(operation);
            db.Add(new LessonSessionAuditEvent(Guid.NewGuid(), sessionId, teacherId, operationId,
                type == LessonSessionOperationType.Complete ? "LESSON_COMPLETED" : "LESSON_VOIDED", required, session.Status, at));
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return new(LessonClosureFailure.None, Receipt(operation));
        }
        catch (DbUpdateConcurrencyException) { return new(LessonClosureFailure.StaleRevision); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 1205 or 1222 })
        { return new(LessonClosureFailure.Busy); }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        { return new(LessonClosureFailure.EvidenceConflict); }
        catch (SqlException exception) when (exception.Number is 1205 or 1222 or 51506)
        { return new(LessonClosureFailure.Busy); }
        finally { db.ChangeTracker.Clear(); }
    }

    private async Task<LessonClosureFailure> CompleteCoreAsync(LessonSession session, IDbContextTransaction transaction,
        LessonClosure closure, IReadOnlyDictionary<Guid, NormalizedChoice> choices, bool excludeUnselected, CancellationToken token)
    {
        Session? calendar = null;
        if (session.CalendarSessionId is { } calendarId)
        {
            await AcquireAsync($"LessonSessionCalendar:{calendarId:D}", false, token);
            calendar = await db.Sessions.SingleOrDefaultAsync(item => item.Id == calendarId
                && item.TeacherAccountId == session.TeacherAccountId, token);
            if (calendar is null || calendar.Status != SessionStatus.InProgress
                || calendar.StudentId != session.StudentId || calendar.GroupId != session.GroupId)
                return LessonClosureFailure.CalendarConflict;
        }

        if (await UnresolvedActivities(session.Id).AnyAsync(token)) return LessonClosureFailure.UnresolvedActivities;
        var candidates = CandidateAttempts(session.Id, session.TeacherAccountId);
        var attemptIds = await candidates.Select(item => item.Id).ToListAsync(token);
        var overrides = choices.Keys.ToArray();
        var reviewed = await CandidateRows(candidates.Where(item => overrides.Contains(item.Id))).ToDictionaryAsync(item => item.AttemptId, token);
        if (choices.Count != reviewed.Count) return LessonClosureFailure.NotFound;
        if (attemptIds.Count != choices.Count && !excludeUnselected) return LessonClosureFailure.Invalid;
        var inclusions = reviewed.Values.Where(item => choices[item.AttemptId].Assistance.HasValue)
            .OrderBy(item => item.StudentId).ThenBy(item => item.AttemptId).ToArray();
        if (inclusions.Any(item => Eligibility(item) != "Eligible")
            || reviewed.Values.Any(item => item.Hidden && choices[item.AttemptId].Reason is not null))
            return LessonClosureFailure.EvidenceIneligible;

        var tasks = inclusions.Select(item => item.TaskId).Distinct().ToArray();
        var targets = (await EligibleTargets().Where(item => tasks.Contains(item.AssessableTaskVersionId))
            .OrderBy(item => item.KnowledgeComponentId).ToListAsync(token))
            .ToLookup(item => item.AssessableTaskVersionId, item => item.KnowledgeComponentId);
        var roots = new Dictionary<Guid, Guid>();
        foreach (var item in inclusions)
        {
            var observed = new EvidenceObservationCommand(item.StudentId, SourceKind, item.AttemptId, item.SubmittedAt,
                item.Difficulty, item.EvidenceType, choices[item.AttemptId].Assistance!.Value, EvidenceContext.Lesson,
                item.EffectivePoints!.Value / item.MaxPoints, targets[item.TaskId].ToArray());
            var write = await evidence.RecordObservationInTransactionAsync(transaction, session.TeacherAccountId, observed, token);
            if (write.Failure != EvidenceWriteFailure.None)
                return write.Failure is EvidenceWriteFailure.Invalid or EvidenceWriteFailure.InvalidKnowledgeTarget
                    ? LessonClosureFailure.EvidenceIneligible : LessonClosureFailure.EvidenceConflict;
            roots.Add(item.AttemptId, write.EvidenceEventId!.Value);
        }

        db.Add(closure);
        db.AddRange(attemptIds.Select(id => new LessonClosureDisposition(session.Id, id,
            roots.TryGetValue(id, out var root) ? root : null, choices.GetValueOrDefault(id)?.Reason)));
        var at = clock.GetUtcNow();
        calendar?.Complete(at);
        await db.SaveChangesAsync(token);
        session.Complete(session.Revision, at);
        return LessonClosureFailure.None;
    }

    private async Task<LessonClosureFailure> VoidCoreAsync(LessonSession session, IDbContextTransaction transaction,
        string reason, CancellationToken token)
    {
        if (!await db.LessonClosures.AsNoTracking().AnyAsync(item => item.LessonSessionId == session.Id, token))
            return LessonClosureFailure.RepairRequired;
        var roots = from manifest in db.LessonClosureDispositions.AsNoTracking()
                    join root in db.EvidenceEvents.AsNoTracking() on manifest.EvidenceRootId equals (Guid?)root.Id
                    where manifest.LessonSessionId == session.Id
                        && root.SourceKind == SourceKind && root.SourceId == manifest.AttemptId
                        && root.SupersedesEvidenceEventId == null
                    select root;
        var terminal = await (
            from root in roots
            join item in db.EvidenceEvents.AsNoTracking() on new { root.StudentId, root.SourceKind, root.SourceId }
                equals new { item.StudentId, item.SourceKind, item.SourceId }
            where !db.EvidenceEvents.Any(next => next.SupersedesEvidenceEventId == item.Id)
            orderby item.StudentId, item.SourceId
            select new { item.Id, item.Kind }).ToListAsync(token);
        if (terminal.Count != await db.LessonClosureDispositions.CountAsync(
            item => item.LessonSessionId == session.Id && item.EvidenceRootId != null, token))
            return LessonClosureFailure.RepairRequired;

        foreach (var predecessor in terminal.Where(item => item.Kind != EvidenceEventKind.Invalidation))
        {
            var write = await evidence.InvalidateInTransactionAsync(transaction, session.TeacherAccountId,
                new(predecessor.Id, "LESSON_VOIDED"), token);
            if (write.Failure != EvidenceWriteFailure.None) return LessonClosureFailure.RepairRequired;
        }

        session.VoidCompleted(session.Revision, clock.GetUtcNow(), reason);
        return LessonClosureFailure.None;
    }

    private IQueryable<LessonSession> Owned(Guid teacherId, Guid sessionId) =>
        db.LessonSessions.Where(item => item.Id == sessionId && item.TeacherAccountId == teacherId);

    private IQueryable<LessonSessionActivity> UnresolvedActivities(Guid sessionId) =>
        db.LessonSessionActivities.AsNoTracking().Where(item => item.LessonSessionId == sessionId
            && (item.Status == LessonSessionActivityStatus.Pending || item.Status == LessonSessionActivityStatus.InProgress
                || item.Status == LessonSessionActivityStatus.Paused));

    private Task<int> AcquireAsync(string resource, bool shared, CancellationToken token)
    {
        var mode = shared ? "Shared" : "Exclusive";
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock {resource}, {mode}, 'Transaction', 3000;
            IF @result < 0 THROW 51506, 'Lesson closure lock is temporarily unavailable.', 1;
            """, token);
    }

    private static LessonClosureReceipt Receipt(LessonSessionOperation operation) =>
        new(operation.LessonSessionId, operation.OperationId, operation.AppliedRevision,
            operation.OperationType == LessonSessionOperationType.Complete ? "Completed" : "Voided", operation.CommittedAtUtc);

    private static bool TryChoice(LessonEvidenceChoice choice, out NormalizedChoice result)
    {
        result = new(null, null);
        if (choice.Disposition == "IncludeAsEvidence" && choice.ExclusionReason is null
            && TryEnum(choice.AssistanceLevel, out AssistanceLevel assistance))
        {
            result = new(assistance, null);
            return true;
        }
        if (choice.Disposition != "ExcludeFromEvidence" || choice.AssistanceLevel is not null
            || !TryText(choice.ExclusionReason, LessonClosureDisposition.ExclusionReasonLimit, out var reason)) return false;
        result = new(null, reason);
        return true;
    }

    private static bool TryEnum<T>(string? text, out T value) where T : struct, Enum =>
        Enum.TryParse(text, out value) && string.Equals(Enum.GetName(value), text, StringComparison.Ordinal);

    private static bool TryText(string? value, int limit, out string? normalized)
    {
        normalized = value?.ReplaceLineEndings("\n").Trim();
        if (string.IsNullOrEmpty(normalized)) normalized = null;
        return normalized is null || (normalized.Length <= limit
            && !normalized.Any(character => char.IsControl(character) && character is not ('\n' or '\t')));
    }

    private static string Fingerprint<T>(T value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    private sealed record NormalizedChoice(AssistanceLevel? Assistance, string? Reason);
}
