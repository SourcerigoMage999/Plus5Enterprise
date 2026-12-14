using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.Evidence;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Domain.Teaching;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLessonClosureService
{
    public Task<LessonClosureResult<LessonClosurePreview>> PreviewAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token) =>
        ReadAsync<LessonClosurePreview>(teacherId, sessionId, page, async session =>
        {
            if (session.Status != LessonSessionStatus.InProgress)
                return new(LessonClosureFailure.Terminal);
            var plan = await db.LessonPlanVersions.AsNoTracking().SingleAsync(item => item.Id == session.LessonPlanVersionId, token);
            var activities = await (
                from runtime in db.LessonSessionActivities.AsNoTracking()
                join source in db.LessonActivities.AsNoTracking() on runtime.SourceLessonActivityId equals (Guid?)source.Id into planned
                from source in planned.DefaultIfEmpty()
                where runtime.LessonSessionId == session.Id
                orderby runtime.SortOrder
                select new ClosureActivity(runtime.Id, runtime.Name, (int?)source.SortOrder, (int?)source.DurationMinutes,
                    runtime.SortOrder, runtime.Status.ToString(), runtime.StatusReason)).ToListAsync(token);
            var attempts = CandidateAttempts(session.Id, teacherId);
            var candidates = CandidateRows(attempts);
            var rows = await candidates.OrderBy(item => item.ActivityOrder).ThenBy(item => item.StudentName)
                .ThenBy(item => item.AttemptId).Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(token);
            var total = await attempts.CountAsync(token);
            var unpublished = await (from item in attempts
                join activity in db.LessonSessionActivities.AsNoTracking() on item.LessonSessionActivityId equals activity.Id
                where activity.FeedbackMode == LessonSessionFeedbackMode.Deferred && activity.FeedbackReleasedAtUtc == null
                select item.Id).CountAsync(token);
            var unresolved = await UnresolvedActivities(session.Id).CountAsync(token);
            return new LessonClosureResult<LessonClosurePreview>(LessonClosureFailure.None,
                new(session.Id, session.Revision, plan.Id, plan.VersionNumber, plan.Goal, plan.TargetDurationMinutes, activities,
                    unresolved, unpublished, total, page, rows.Count > PageSize, rows.Take(PageSize).Select(item =>
                        new ClosureCandidate(item.AttemptId, item.ParticipantId, item.StudentName, item.ActivityId, item.ActivityName,
                            item.UsageId, item.MaterialId, item.MaterialTitle, item.MaterialNumber, item.TaskId, item.TaskNumber,
                            item.Prompt, Eligibility(item), item.EffectivePoints.HasValue && item.MaxPoints > 0
                                ? item.EffectivePoints / item.MaxPoints : null)).ToArray()));
        }, token);

    public Task<LessonClosureResult<LessonClosureRecord>> RecordAsync(Guid teacherId, Guid sessionId, int page, CancellationToken token) =>
        ReadAsync<LessonClosureRecord>(teacherId, sessionId, page, async session =>
        {
            var closure = await db.LessonClosures.AsNoTracking().SingleOrDefaultAsync(item => item.LessonSessionId == session.Id, token);
            if (closure is null || session.CompletedAtUtc is not { } completed)
                return new(LessonClosureFailure.NotFound);
            var manifest = await (
                from item in db.LessonClosureDispositions.AsNoTracking()
                join attempt in db.StudentAttempts.AsNoTracking() on item.AttemptId equals attempt.Id
                where item.LessonSessionId == session.Id
                orderby attempt.LessonSessionActivityId, item.AttemptId
                select new ClosureManifestItem(attempt.Id, attempt.LessonSessionParticipantId, attempt.LessonSessionActivityId,
                    attempt.MaterialUsageId, attempt.MaterialVersionId, attempt.AssessableTaskVersionId,
                    item.EvidenceRootId, item.ExclusionReason)).Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(token);
            return new LessonClosureResult<LessonClosureRecord>(LessonClosureFailure.None,
                new(session.Id, session.LessonPlanVersionId, session.CalendarSessionId, session.Revision, session.Status.ToString(),
                    closure.GoalOutcome.ToString(), completed, session.VoidedAtUtc, session.VoidReason, closure.ClosureSummary,
                    closure.ObservedDifficulties, closure.FollowUpText, closure.HomeworkSuggestionText, page,
                    manifest.Count > PageSize, manifest.Take(PageSize).ToArray()));
        }, token);

    private async Task<LessonClosureResult<T>> ReadAsync<T>(Guid teacherId, Guid sessionId, int page,
        Func<LessonSession, Task<LessonClosureResult<T>>> read, CancellationToken token)
    {
        if (page is < 1 or > 100_000) return new(LessonClosureFailure.Invalid);
        var owned = Owned(teacherId, sessionId).AsNoTracking();
        try
        {
            if (!await owned.AnyAsync(token)) return new(LessonClosureFailure.NotFound);
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            await AcquireAsync($"LessonSessionMutation:{sessionId:D}", true, token);
            var session = await owned.SingleOrDefaultAsync(token);
            if (session is null) return new(LessonClosureFailure.NotFound);
            var result = await read(session);
            await transaction.CommitAsync(token);
            return result;
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222 or 51506)
        { return new(LessonClosureFailure.Busy); }
    }

    private IQueryable<StudentAttempt> CandidateAttempts(Guid sessionId, Guid owner)
    {
        var attempts =
            from attempt in db.StudentAttempts.AsNoTracking()
            join participant in db.LessonSessionParticipants.AsNoTracking() on attempt.LessonSessionParticipantId equals participant.Id
            join student in db.Students.AsNoTracking() on participant.StudentId equals student.Id
            where attempt.LessonSessionId == sessionId && participant.LessonSessionId == sessionId
                && participant.TeacherAccountId == owner && student.TeacherAccountId == owner && attempt.StudentId == student.Id
            select attempt;
        return attempts.Where(item => !attempts.Any(later => later.LessonSessionParticipantId == item.LessonSessionParticipantId
            && later.LessonSessionActivityId == item.LessonSessionActivityId && later.MaterialUsageId == item.MaterialUsageId
            && later.AssessableTaskVersionId == item.AssessableTaskVersionId && later.AttemptNumber > item.AttemptNumber));
    }

    private IQueryable<AssessableTaskVersionKnowledgeComponent> EligibleTargets() =>
        from target in db.AssessableTaskVersionKnowledgeComponents.AsNoTracking()
        join component in db.KnowledgeComponents.AsNoTracking() on target.KnowledgeComponentId equals component.Id
        join model in db.KnowledgeModels.AsNoTracking() on component.KnowledgeModelId equals model.Id
        where (model.Status == KnowledgeModelStatus.Published || model.Status == KnowledgeModelStatus.Retired)
            && !db.KnowledgeComponents.Any(child => child.ParentComponentId == component.Id)
        select target;

    private IQueryable<CandidateRow> CandidateRows(IQueryable<StudentAttempt> attempts) =>
        from attempt in attempts
        join activity in db.LessonSessionActivities.AsNoTracking() on attempt.LessonSessionActivityId equals activity.Id
        join student in db.Students.AsNoTracking() on attempt.StudentId equals student.Id
        join task in db.AssessableTaskVersions.AsNoTracking() on attempt.AssessableTaskVersionId equals task.Id
        join material in db.MaterialVersions.AsNoTracking() on attempt.MaterialVersionId equals material.Id
        let hidden = activity.FeedbackMode == LessonSessionFeedbackMode.Deferred && activity.FeedbackReleasedAtUtc == null
        select new CandidateRow
        {
            AttemptId = attempt.Id, ParticipantId = attempt.LessonSessionParticipantId, StudentId = student.Id,
            StudentName = student.FirstName + " " + student.LastName, ActivityId = activity.Id, ActivityName = activity.Name,
            ActivityOrder = activity.SortOrder, UsageId = attempt.MaterialUsageId, MaterialId = material.Id,
            MaterialTitle = material.Title, MaterialNumber = material.VersionNumber, TaskId = task.Id,
            TaskNumber = task.VersionNumber, Prompt = task.Prompt, Hidden = hidden, MaxPoints = attempt.MaxPoints,
            EffectivePoints = hidden ? null : db.StudentAttemptCorrections.AsNoTracking().Where(item => item.StudentAttemptId == attempt.Id)
                .OrderByDescending(item => item.CorrectedAtUtc).ThenByDescending(item => item.Id)
                .Select(item => (decimal?)item.EarnedPoints).FirstOrDefault() ?? attempt.EarnedPoints,
            Difficulty = task.Difficulty, EvidenceType = task.EvidenceType, SubmittedAt = attempt.SubmittedAtUtc,
            Supported = task.TaskTypeCode == AssessableTaskVersion.SingleChoiceQuickCheckTypeCode
                && task.MaterialVersionId == material.Id,
            HasLeaf = EligibleTargets().Any(item => item.AssessableTaskVersionId == task.Id),
        };

    private static string Eligibility(CandidateRow item) => item.Hidden ? "DeferredPending"
        : item.Supported && item.HasLeaf && item.Difficulty is >= 1 and <= 5 && Enum.IsDefined(item.EvidenceType)
            && item.MaxPoints == 1m && item.EffectivePoints is 0m or 1m ? "Eligible" : "NotEligible";

    private sealed class CandidateRow
    {
        public Guid AttemptId { get; init; }
        public Guid ParticipantId { get; init; }
        public Guid StudentId { get; init; }
        public string StudentName { get; init; } = "";
        public Guid ActivityId { get; init; }
        public string ActivityName { get; init; } = "";
        public int ActivityOrder { get; init; }
        public Guid UsageId { get; init; }
        public Guid MaterialId { get; init; }
        public string MaterialTitle { get; init; } = "";
        public int MaterialNumber { get; init; }
        public Guid TaskId { get; init; }
        public int TaskNumber { get; init; }
        public string Prompt { get; init; } = "";
        public bool Hidden { get; init; }
        public decimal MaxPoints { get; init; }
        public decimal? EffectivePoints { get; init; }
        public int Difficulty { get; init; }
        public EvidenceType EvidenceType { get; init; }
        public DateTimeOffset SubmittedAt { get; init; }
        public bool Supported { get; init; }
        public bool HasLeaf { get; init; }
    }
}
