using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Plus5.Application.LessonSessions;
using Plus5.Application.Materials;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.LessonSessions;

public sealed class EfActivityRuntimeService(Plus5DbContext db) : IActivityRuntimeService
{
    public async Task<RuntimeInstructionView?> GetInstructionAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, int slideNumber, CancellationToken cancellationToken)
    {
        if (slideNumber is < 1 or > 200) return null;
        var source = await (
            from session in db.LessonSessions.AsNoTracking()
            join activity in db.LessonSessionActivities.AsNoTracking() on session.Id equals activity.LessonSessionId
            join version in db.MaterialVersions.AsNoTracking() on activity.CurrentMaterialVersionId equals version.Id
            join material in db.Materials.AsNoTracking() on version.MaterialId equals material.Id
            where session.Id == lessonSessionId && session.TeacherAccountId == teacherId
                && activity.Id == activityId && version.Status != MaterialVersionStatus.Draft
                && (material.OwnerTeacherId == teacherId || (material.Visibility == MaterialVisibility.Shared
                    && db.MaterialShares.Any(share => share.MaterialId == material.Id
                        && share.SharedWithTeacherId == teacherId && share.Permission == MaterialShareAccess.Use)))
            select new { version.Id, version.Title, version.Description })
            .SingleOrDefaultAsync(cancellationToken);
        if (source is null) return null;
        var slides = db.PresentationSlides.AsNoTracking().Where(item => item.MaterialVersionId == source.Id);
        var slideCount = await slides.CountAsync(cancellationToken);
        if (slideCount == 0) return new(source.Title, source.Description, 0, 0, []);
        var slideId = await slides.OrderBy(item => item.SortOrder).Skip(slideNumber - 1)
            .Select(item => (Guid?)item.Id).FirstOrDefaultAsync(cancellationToken);
        if (!slideId.HasValue) return null;
        var elements = await db.PresentationElements.AsNoTracking()
            .Where(item => item.PresentationSlideId == slideId.Value && item.MaterialVersionId == source.Id)
            .OrderBy(item => item.Y).ThenBy(item => item.X).ThenBy(item => item.ZIndex)
            .Select(item => new { item.ElementTypeCode, item.PayloadJson }).ToListAsync(cancellationToken);
        return new(source.Title, source.Description, slideCount, slideNumber, elements.Select(item =>
            ProjectInstruction(item.ElementTypeCode, item.PayloadJson)).Where(item => item is not null)
            .Select(item => item!).ToArray());
    }

    private static RuntimeInstructionElementView? ProjectInstruction(string kind, string payloadJson)
    {
        using var payload = JsonDocument.Parse(payloadJson);
        var root = payload.RootElement;
        var fields = kind switch
        {
            "TEXT" => new[] { "text" },
            "RULE" => ["title", "rule", "body"],
            "EXAMPLE" => ["title", "example", "explanation"],
            "VOCABULARY" => ["term", "definition", "example"],
            "QUESTION" => ["question"],
            "IMAGE" => ["altText"],
            "VIDEO" => ["title"],
            _ => [],
        };
        if (kind == "TABLE" && root.TryGetProperty("cells", out var cells))
            return new(kind, null, cells.EnumerateArray()
                .Select(row => (IReadOnlyList<string>)row.EnumerateArray()
                    .Select(cell => cell.GetString() ?? string.Empty).ToArray()).ToArray());
        if (fields.Length == 0) return null;
        var text = string.Join("\n", fields.Select(field => root.TryGetProperty(field, out var property)
            && property.ValueKind == JsonValueKind.String ? property.GetString() : null)
            .Where(value => !string.IsNullOrWhiteSpace(value)));
        return string.IsNullOrEmpty(text) ? null : new(kind, text, []);
    }

    public async Task<IReadOnlyList<RuntimeKnowledgeBlockView>?> GetKnowledgeBlocksAsync(
        Guid teacherId, Guid lessonSessionId, CancellationToken cancellationToken)
    {
        var session = await db.LessonSessions.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == lessonSessionId && item.TeacherAccountId == teacherId, cancellationToken);
        if (session is null) return null;
        return await KnowledgeBlocks(session.StudentId.HasValue)
            .OrderBy(item => item.DisplayName).ThenBy(item => item.Id).Take(50)
            .Select(item => new RuntimeKnowledgeBlockView(item.Id, item.DisplayName,
                item.OptimalDurationMinutes ?? 5)).ToListAsync(cancellationToken);
    }

    private IQueryable<KnowledgeBlockVersion> KnowledgeBlocks(bool individual)
    {
        var participant = individual ? KnowledgeBlockParticipantApplicability.Individual
            : KnowledgeBlockParticipantApplicability.Group;
        return from block in db.KnowledgeBlocks.AsNoTracking()
               join version in db.KnowledgeBlockVersions.AsNoTracking()
                   on block.CurrentPublishedVersionId equals version.Id
               where block.Status == KnowledgeBlockStatus.Active
                   && version.Status == KnowledgeBlockVersionStatus.Published
                   && version.HomeworkMode != KnowledgeBlockHomeworkMode.RequiresHomeworkContext
                   && (version.ParticipantApplicability == KnowledgeBlockParticipantApplicability.Both
                       || version.ParticipantApplicability == participant)
               select version;
    }

    public Task<ActivityRuntimeResult> TransitionAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, ActivityTransitionAction action, string? feedbackMode,
        Guid? materialVersionId, string? reason, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.ActivityTransition,
            $"TRANSITION|{activityId:D}|{action}|{feedbackMode}|{materialVersionId?.ToString("D")}|{reason?.Trim()}",
            async (session, now, token) =>
            {
                var activity = await ActivityAsync(session.Id, activityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                var oldStatus = activity.Status;
                switch (action)
                {
                    case ActivityTransitionAction.Start:
                        if (await db.LessonSessionActivities.AnyAsync(item =>
                            item.LessonSessionId == session.Id
                            && item.Id != activity.Id
                            && item.Status == LessonSessionActivityStatus.InProgress, token))
                            return ActivityRuntimeFailure.InvalidLifecycle;
                        var mode = string.Equals(feedbackMode, "Deferred", StringComparison.OrdinalIgnoreCase)
                            ? LessonSessionFeedbackMode.Deferred
                            : LessonSessionFeedbackMode.Immediate;
                        activity.Start(now, mode);
                        var availableMaterials = await db.LessonSessionActivityMaterialVersions
                            .AsNoTracking().Where(item => item.LessonSessionActivityId == activity.Id)
                            .Select(item => item.MaterialVersionId).ToListAsync(token);
                        Guid? selectedMaterial = materialVersionId;
                        if (selectedMaterial.HasValue && !availableMaterials.Contains(selectedMaterial.Value))
                            return ActivityRuntimeFailure.MaterialUnavailable;
                        if (!selectedMaterial.HasValue && availableMaterials.Count == 1)
                            selectedMaterial = availableMaterials[0];
                        if (!selectedMaterial.HasValue && availableMaterials.Count > 1)
                            return ActivityRuntimeFailure.Invalid;
                        if (selectedMaterial.HasValue)
                        {
                            db.Add(new LessonSessionActivityMaterialUsage(Guid.NewGuid(),
                                session.Id, activity.Id, selectedMaterial.Value, now));
                            var firstTask = await db.LessonSessionActivityAssessableTaskVersions
                                .AsNoTracking().Where(item => item.LessonSessionActivityId == activity.Id
                                    && item.MaterialVersionId == selectedMaterial.Value)
                                .Join(db.AssessableTaskVersions.AsNoTracking(), mapping => mapping.AssessableTaskVersionId,
                                    task => task.Id, (mapping, task) => task)
                                .OrderBy(task => task.SortOrder).Select(task => (Guid?)task.Id)
                                .FirstOrDefaultAsync(token);
                            if (firstTask.HasValue) activity.SelectTask(selectedMaterial.Value, firstTask.Value);
                            else activity.ClearSelectedTask(selectedMaterial.Value);
                        }
                        break;
                    case ActivityTransitionAction.Pause:
                        activity.Pause(now);
                        break;
                    case ActivityTransitionAction.Resume:
                        if (await db.LessonSessionActivities.AnyAsync(item =>
                            item.LessonSessionId == session.Id && item.Id != activity.Id
                            && item.Status == LessonSessionActivityStatus.InProgress, token))
                            return ActivityRuntimeFailure.InvalidLifecycle;
                        activity.Resume(now);
                        break;
                    case ActivityTransitionAction.Complete:
                        if (!await CompletionSatisfiedAsync(session.Id, activity.Id, token))
                            return ActivityRuntimeFailure.InvalidLifecycle;
                        activity.Finish(LessonSessionActivityStatus.Completed, null, now);
                        await CloseUsageAsync(activity.Id, now, token);
                        break;
                    case ActivityTransitionAction.Partial:
                        activity.Finish(LessonSessionActivityStatus.Partial, reason, now);
                        await CloseUsageAsync(activity.Id, now, token);
                        break;
                    case ActivityTransitionAction.Skip:
                        activity.Finish(LessonSessionActivityStatus.Skipped, reason, now);
                        await CloseUsageAsync(activity.Id, now, token);
                        break;
                    default:
                        return ActivityRuntimeFailure.Invalid;
                }
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, action.ToString().ToUpperInvariant(),
                    oldStatus, activity.Status, now, reason));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    public Task<ActivityRuntimeResult> AddAdHocAsync(Guid teacherId, Guid lessonSessionId,
        string name, string? studentInstructions, int durationMinutes,
        Guid? knowledgeBlockVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.AddAdHocActivity,
            JsonSerializer.Serialize(new { Name = name?.Trim(), Instructions = studentInstructions?.Trim(),
                durationMinutes, knowledgeBlockVersionId }),
            async (session, now, token) =>
            {
                if (knowledgeBlockVersionId.HasValue)
                {
                    var eligible = await KnowledgeBlocks(session.StudentId.HasValue)
                        .AnyAsync(item => item.Id == knowledgeBlockVersionId.Value, token);
                    if (!eligible) return ActivityRuntimeFailure.NotFound;
                }
                var count = await db.LessonSessionActivities.CountAsync(item =>
                    item.LessonSessionId == session.Id, token);
                if (count >= 200) return ActivityRuntimeFailure.Invalid;
                var activity = new LessonSessionActivity(Guid.NewGuid(), session.Id, null,
                    LessonSessionActivityOrigin.AdHoc, count, knowledgeBlockVersionId,
                    name ?? string.Empty, LessonActivityPurpose.Other, durationMinutes,
                    LessonActivityWorkMode.Individual, null, null, null,
                    studentInstructions, null, true, true, false);
                if (knowledgeBlockVersionId.HasValue)
                {
                    var active = await db.LessonSessionActivities.SingleOrDefaultAsync(item =>
                        item.LessonSessionId == session.Id
                        && item.Status == LessonSessionActivityStatus.InProgress, token);
                    if (active is not null)
                    {
                        active.Pause(now);
                        db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                            active.Id, teacherId, operationId, "PAUSE",
                            LessonSessionActivityStatus.InProgress, active.Status, now));
                        await db.SaveChangesAsync(token);
                    }
                    activity.Start(now, LessonSessionFeedbackMode.Immediate);
                    db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                        activity.Id, teacherId, operationId, "START",
                        LessonSessionActivityStatus.Pending, activity.Status, now));
                }
                db.Add(activity);
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, "AD_HOC_ADDED", null,
                    LessonSessionActivityStatus.Pending, now));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    public Task<ActivityRuntimeResult> ChangeMaterialAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid materialVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.ChangeMaterial,
            $"CHANGE_MATERIAL|{activityId:D}|{materialVersionId:D}",
            async (session, now, token) =>
            {
                var activity = await ActivityAsync(session.Id, activityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                if (activity.Status is not (LessonSessionActivityStatus.InProgress
                    or LessonSessionActivityStatus.Paused))
                    return ActivityRuntimeFailure.InvalidLifecycle;
                if (!await MaterialAvailableAsync(teacherId, materialVersionId, token))
                    return ActivityRuntimeFailure.NotFound;

                await CloseUsageAsync(activity.Id, now, token);
                await db.SaveChangesAsync(token);
                var materialMappingExists = await db.LessonSessionActivityMaterialVersions
                    .AnyAsync(item => item.LessonSessionActivityId == activity.Id
                        && item.MaterialVersionId == materialVersionId, token);
                if (!materialMappingExists)
                    db.Add(new LessonSessionActivityMaterialVersion(activity.Id, materialVersionId));
                var taskIds = await db.AssessableTaskVersions.AsNoTracking()
                    .Where(item => item.MaterialVersionId == materialVersionId
                        && item.TaskTypeCode == AssessableTaskVersion.SingleChoiceQuickCheckTypeCode)
                    .OrderBy(item => item.SortOrder).Select(item => item.Id).ToListAsync(token);
                var existingTaskIds = await db.LessonSessionActivityAssessableTaskVersions.AsNoTracking()
                    .Where(item => item.LessonSessionActivityId == activity.Id
                        && item.MaterialVersionId == materialVersionId)
                    .Select(item => item.AssessableTaskVersionId).ToListAsync(token);
                db.AddRange(taskIds.Except(existingTaskIds).Select(taskId =>
                    new LessonSessionActivityAssessableTaskVersion(activity.Id,
                        materialVersionId, taskId)));
                db.Add(new LessonSessionActivityMaterialUsage(Guid.NewGuid(), session.Id,
                    activity.Id, materialVersionId, now));
                if (taskIds.Count > 0) activity.SelectTask(materialVersionId, taskIds[0]);
                else activity.ClearSelectedTask(materialVersionId);
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, "MATERIAL_CHANGED", activity.Status,
                    activity.Status, now));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    public Task<ActivityRuntimeResult> SelectTaskAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid assessableTaskVersionId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.SelectTask,
            $"SELECT_TASK|{activityId:D}|{assessableTaskVersionId:D}",
            async (session, now, token) =>
            {
                var activity = await ActivityAsync(session.Id, activityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                var mapping = await db.LessonSessionActivityAssessableTaskVersions.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.LessonSessionActivityId == activity.Id
                        && item.AssessableTaskVersionId == assessableTaskVersionId, token);
                if (mapping is null) return ActivityRuntimeFailure.NotFound;
                var openUsage = await db.LessonSessionActivityMaterialUsages.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.LessonSessionActivityId == activity.Id
                        && item.EndedAtUtc == null, token);
                if (openUsage?.MaterialVersionId != mapping.MaterialVersionId)
                    return ActivityRuntimeFailure.InvalidLifecycle;
                activity.SelectTask(mapping.MaterialVersionId, assessableTaskVersionId);
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, "TASK_SELECTED", activity.Status,
                    activity.Status, now));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    public Task<ActivityRuntimeResult> SubmitAttemptAsync(Guid teacherId, Guid lessonSessionId,
        Guid activityId, Guid participantId, Guid assessableTaskVersionId,
        string selectedOptionKey, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.SubmitAttempt,
            $"SUBMIT_ATTEMPT|{activityId:D}|{participantId:D}|{assessableTaskVersionId:D}|{selectedOptionKey?.Trim().ToUpperInvariant()}",
            async (session, now, token) =>
            {
                var activity = await ActivityAsync(session.Id, activityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                var participant = await db.LessonSessionParticipants.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.Id == participantId
                        && item.LessonSessionId == session.Id, token);
                if (participant is null) return ActivityRuntimeFailure.NotFound;
                if (!await db.LessonSessionActivityAssessableTaskVersions.AsNoTracking().AnyAsync(item =>
                    item.LessonSessionActivityId == activityId
                    && item.AssessableTaskVersionId == assessableTaskVersionId, token))
                    return ActivityRuntimeFailure.NotFound;
                if (activity.Status != LessonSessionActivityStatus.InProgress
                    || activity.CurrentAssessableTaskVersionId != assessableTaskVersionId)
                    return ActivityRuntimeFailure.InvalidLifecycle;
                var usage = await db.LessonSessionActivityMaterialUsages.AsNoTracking()
                    .SingleOrDefaultAsync(item => item.LessonSessionActivityId == activity.Id
                        && item.EndedAtUtc == null, token);
                if (usage is null) return ActivityRuntimeFailure.InvalidLifecycle;
                var task = await db.AssessableTaskVersions.AsNoTracking().SingleOrDefaultAsync(item =>
                    item.Id == assessableTaskVersionId
                    && item.MaterialVersionId == usage.MaterialVersionId
                    && item.TaskTypeCode == AssessableTaskVersion.SingleChoiceQuickCheckTypeCode, token);
                if (task?.AuthoringPayloadJson is null) return ActivityRuntimeFailure.NotFound;
                var optionKey = selectedOptionKey?.Trim().ToUpperInvariant() ?? string.Empty;
                var options = QuickCheckAuthoringPayloadRegistry.ReadOptions(task.AuthoringPayloadJson);
                if (!options.Any(option => option.Key == optionKey)) return ActivityRuntimeFailure.Invalid;
                var existing = await db.StudentAttempts.AsNoTracking().Where(item =>
                    item.LessonSessionActivityId == activity.Id
                    && item.StudentId == participant.StudentId
                    && item.AssessableTaskVersionId == task.Id)
                    .OrderBy(item => item.AttemptNumber).ToListAsync(token);
                if (existing.Count >= 3) return ActivityRuntimeFailure.AttemptLimitReached;
                if (await HasEffectiveCorrectAttemptAsync(existing, token))
                    return ActivityRuntimeFailure.TaskCompleted;
                var isCorrect = string.Equals(optionKey, task.CorrectAnswer,
                    StringComparison.Ordinal);
                var attempt = new StudentAttempt(Guid.NewGuid(), session.Id, activity.Id,
                    participant.Id, participant.StudentId, usage.Id, usage.MaterialVersionId,
                    task.Id, existing.Count + 1, optionKey, isCorrect,
                    isCorrect ? task.MaxPoints : 0m, task.MaxPoints, operationId,
                    Hash($"SUBMIT_ATTEMPT|{activityId:D}|{participantId:D}|{task.Id:D}|{optionKey}"),
                    now);
                db.Add(attempt);
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, "ATTEMPT_SUBMITTED", activity.Status,
                    activity.Status, now));
                return ActivityRuntimeFailure.None;
            }, cancellationToken, operationIdForAttempt: operationId);

    public Task<ActivityRuntimeResult> ReleaseFeedbackAsync(Guid teacherId,
        Guid lessonSessionId, Guid activityId, Guid operationId, long expectedRevision,
        CancellationToken cancellationToken) => ExecuteAsync(teacherId, lessonSessionId,
            operationId, expectedRevision, LessonSessionOperationType.ReleaseFeedback,
            $"RELEASE_FEEDBACK|{activityId:D}",
            async (session, now, token) =>
            {
                var activity = await ActivityAsync(session.Id, activityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                activity.ReleaseFeedback(now);
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    activity.Id, teacherId, operationId, "FEEDBACK_RELEASED", activity.Status,
                    activity.Status, now));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    public Task<ActivityRuntimeResult> CorrectAttemptAsync(Guid teacherId,
        Guid lessonSessionId, Guid attemptId, string selectedOptionKey, string reason,
        Guid operationId, long expectedRevision, CancellationToken cancellationToken) =>
        ExecuteAsync(teacherId, lessonSessionId, operationId, expectedRevision,
            LessonSessionOperationType.CorrectAttempt,
            $"CORRECT_ATTEMPT|{attemptId:D}|{selectedOptionKey?.Trim().ToUpperInvariant()}|{reason?.Trim()}",
            async (session, now, token) =>
            {
                var attempt = await db.StudentAttempts.AsNoTracking().SingleOrDefaultAsync(item =>
                    item.Id == attemptId && item.LessonSessionId == session.Id, token);
                if (attempt is null) return ActivityRuntimeFailure.NotFound;
                var activity = await ActivityAsync(session.Id, attempt.LessonSessionActivityId, token);
                if (activity is null) return ActivityRuntimeFailure.NotFound;
                var task = await db.AssessableTaskVersions.AsNoTracking().SingleAsync(item =>
                    item.Id == attempt.AssessableTaskVersionId, token);
                var optionKey = selectedOptionKey?.Trim().ToUpperInvariant() ?? string.Empty;
                var options = task.AuthoringPayloadJson is null ? []
                    : QuickCheckAuthoringPayloadRegistry.ReadOptions(task.AuthoringPayloadJson);
                if (!options.Any(option => option.Key == optionKey)) return ActivityRuntimeFailure.Invalid;
                var isCorrect = string.Equals(optionKey, task.CorrectAnswer, StringComparison.Ordinal);
                db.Add(new StudentAttemptCorrection(Guid.NewGuid(), attempt.Id, session.Id,
                    teacherId, operationId, optionKey, isCorrect,
                    isCorrect ? task.MaxPoints : 0m, reason ?? string.Empty, now));
                db.Add(new LessonSessionActivityAuditEvent(Guid.NewGuid(), session.Id,
                    attempt.LessonSessionActivityId, teacherId, operationId,
                    "ATTEMPT_CORRECTED", activity.Status, activity.Status, now,
                    reason));
                return ActivityRuntimeFailure.None;
            }, cancellationToken);

    private async Task<ActivityRuntimeResult> ExecuteAsync(Guid teacherId,
        Guid lessonSessionId, Guid operationId, long expectedRevision,
        LessonSessionOperationType operationType, string fingerprint,
        Func<LessonSession, DateTimeOffset, CancellationToken, Task<ActivityRuntimeFailure>> mutation,
        CancellationToken cancellationToken, Guid? operationIdForAttempt = null)
    {
        if (teacherId == Guid.Empty || lessonSessionId == Guid.Empty || operationId == Guid.Empty
            || expectedRevision <= 0) return new(ActivityRuntimeFailure.Invalid);
        var requestHash = Hash(fingerprint);
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            await AcquireLockAsync($"LessonSessionOperation:{teacherId:D}:{operationId:D}", cancellationToken);
            await AcquireLockAsync($"LessonSessionMutation:{lessonSessionId:D}", cancellationToken);
            var prior = await db.LessonSessionOperations.AsNoTracking().SingleOrDefaultAsync(item =>
                item.TeacherAccountId == teacherId && item.OperationId == operationId,
                cancellationToken);
            if (prior is not null)
            {
                if (prior.LessonSessionId != lessonSessionId
                    || prior.OperationType != operationType
                    || !string.Equals(prior.RequestHash, requestHash, StringComparison.Ordinal))
                    return new(ActivityRuntimeFailure.OperationMismatch);
                StudentAttemptView? priorAttempt = null;
                if (prior.OperationType == LessonSessionOperationType.SubmitAttempt)
                {
                    var attempt = await db.StudentAttempts.AsNoTracking().SingleOrDefaultAsync(item =>
                        item.LessonSessionId == lessonSessionId && item.OperationId == operationId,
                        cancellationToken);
                    if (attempt is not null) priorAttempt = await MapAsync(attempt, cancellationToken);
                }
                return new(ActivityRuntimeFailure.None, prior.AppliedRevision,
                    prior.CommittedAtUtc, priorAttempt);
            }

            var session = await db.LessonSessions.SingleOrDefaultAsync(item =>
                item.Id == lessonSessionId && item.TeacherAccountId == teacherId,
                cancellationToken);
            if (session is null) return new(ActivityRuntimeFailure.NotFound);
            if (session.Status != LessonSessionStatus.InProgress)
                return new(ActivityRuntimeFailure.InvalidLifecycle);
            if (session.Revision != expectedRevision)
                return new(ActivityRuntimeFailure.ConcurrencyConflict);
            var now = DateTimeOffset.UtcNow;
            ActivityRuntimeFailure failure;
            try { failure = await mutation(session, now, cancellationToken); }
            catch (ArgumentException) { return new(ActivityRuntimeFailure.Invalid); }
            catch (InvalidOperationException) { return new(ActivityRuntimeFailure.InvalidLifecycle); }
            if (failure != ActivityRuntimeFailure.None) return new(failure);

            session.CommitMutation(expectedRevision, now);
            db.Add(new LessonSessionOperation(Guid.NewGuid(), teacherId, session.Id,
                operationId, operationType, requestHash, expectedRevision, session.Revision, now));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            StudentAttemptView? attemptView = null;
            if (operationIdForAttempt.HasValue)
            {
                var attempt = await db.StudentAttempts.AsNoTracking().SingleAsync(item =>
                    item.LessonSessionId == lessonSessionId
                    && item.OperationId == operationIdForAttempt.Value, cancellationToken);
                attemptView = await MapAsync(attempt, cancellationToken);
            }
            return new(ActivityRuntimeFailure.None, session.Revision, now, attemptView, true);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(ActivityRuntimeFailure.ConcurrencyConflict);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException
            { Number: 2601 or 2627 or 51221 or 51222 or 51223 or 51224 })
        {
            return new(ActivityRuntimeFailure.ConcurrencyConflict);
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222
            or 2601 or 2627 or 51221 or 51222 or 51223 or 51224)
        {
            return new(ActivityRuntimeFailure.ConcurrencyConflict);
        }
    }

    private Task<LessonSessionActivity?> ActivityAsync(Guid sessionId, Guid activityId,
        CancellationToken cancellationToken) => db.LessonSessionActivities.SingleOrDefaultAsync(item =>
            item.Id == activityId && item.LessonSessionId == sessionId, cancellationToken);

    private async Task CloseUsageAsync(Guid activityId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var usage = await db.LessonSessionActivityMaterialUsages.SingleOrDefaultAsync(item =>
            item.LessonSessionActivityId == activityId && item.EndedAtUtc == null,
            cancellationToken);
        usage?.End(now);
    }

    private async Task<bool> CompletionSatisfiedAsync(Guid sessionId, Guid activityId,
        CancellationToken cancellationToken)
    {
        var currentMaterial = await db.LessonSessionActivityMaterialUsages.AsNoTracking()
            .Where(item => item.LessonSessionActivityId == activityId && item.EndedAtUtc == null)
            .Select(item => (Guid?)item.MaterialVersionId).SingleOrDefaultAsync(cancellationToken);
        if (currentMaterial is null) return true;
        var taskIds = await db.LessonSessionActivityAssessableTaskVersions.AsNoTracking()
            .Where(item => item.LessonSessionActivityId == activityId && item.MaterialVersionId == currentMaterial)
            .Select(item => item.AssessableTaskVersionId).ToListAsync(cancellationToken);
        if (taskIds.Count == 0) return true;
        var studentIds = await db.LessonSessionParticipants.AsNoTracking()
            .Where(item => item.LessonSessionId == sessionId)
            .Select(item => item.StudentId).ToListAsync(cancellationToken);
        if (studentIds.Count == 0) return false;
        var completedPairs = await db.StudentAttempts.AsNoTracking()
            .Where(item => item.LessonSessionActivityId == activityId
                && studentIds.Contains(item.StudentId)
                && taskIds.Contains(item.AssessableTaskVersionId))
            .Select(item => new { item.StudentId, item.AssessableTaskVersionId })
            .Distinct().CountAsync(cancellationToken);
        return completedPairs == studentIds.Count * taskIds.Count;
    }

    private async Task<bool> MaterialAvailableAsync(Guid teacherId, Guid materialVersionId,
        CancellationToken cancellationToken)
    {
        var version = await db.MaterialVersions.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == materialVersionId && item.Status == MaterialVersionStatus.Active,
            cancellationToken);
        if (version is null) return false;
        var material = await db.Materials.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == version.MaterialId && item.Status == MaterialStatus.Active
            && item.ArchivedAtUtc == null && item.CurrentVersionId == version.Id,
            cancellationToken);
        if (material is null) return false;
        var access = material.OwnerTeacherId == teacherId || (material.Visibility == MaterialVisibility.Shared
            && await db.MaterialShares.AsNoTracking()
            .AnyAsync(item => item.MaterialId == material.Id
                && item.SharedWithTeacherId == teacherId
                && item.Permission == MaterialShareAccess.Use, cancellationToken));
        return access && await db.MaterialFiles.AsNoTracking().AnyAsync(item =>
            item.MaterialVersionId == version.Id && item.Status == MaterialFileStatus.Clean,
            cancellationToken);
    }

    private async Task<bool> HasEffectiveCorrectAttemptAsync(IReadOnlyList<StudentAttempt> attempts,
        CancellationToken cancellationToken)
    {
        foreach (var attempt in attempts)
        {
            var correction = await db.StudentAttemptCorrections.AsNoTracking()
                .Where(item => item.StudentAttemptId == attempt.Id)
                .OrderByDescending(item => item.CorrectedAtUtc).ThenByDescending(item => item.Id)
                .Select(item => (bool?)item.IsCorrect).FirstOrDefaultAsync(cancellationToken);
            if (correction ?? attempt.IsCorrect) return true;
        }
        return false;
    }

    private async Task AcquireLockAsync(string resource, CancellationToken cancellationToken)
    {
        var connection = (SqlConnection)db.Database.GetDbConnection();
        var transaction = (SqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction()
            ?? throw new InvalidOperationException("A transaction is required for application locks.");
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource, 'Exclusive', 'Transaction', 10000; SELECT @result;";
        command.Parameters.Add(new SqlParameter("@Resource", SqlDbType.NVarChar, 255) { Value = resource });
        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken),
            CultureInfo.InvariantCulture);
        if (result < 0) throw new InvalidOperationException($"SQL application lock failed with code {result}.");
    }

    private async Task<StudentAttemptView> MapAsync(StudentAttempt item, CancellationToken cancellationToken)
    {
        var visible = await db.LessonSessionActivities.AsNoTracking()
            .AnyAsync(activity => activity.Id == item.LessonSessionActivityId
                && (activity.FeedbackMode == LessonSessionFeedbackMode.Immediate
                    || activity.FeedbackReleasedAtUtc != null), cancellationToken);
        return new(item.Id, item.LessonSessionActivityId, item.LessonSessionParticipantId,
            item.StudentId, item.AssessableTaskVersionId, item.AttemptNumber, item.SelectedOptionKey,
            visible ? item.IsCorrect : null, visible ? item.EarnedPoints : null,
            item.MaxPoints, item.SubmittedAtUtc);
    }

    private static string Hash(string value) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
