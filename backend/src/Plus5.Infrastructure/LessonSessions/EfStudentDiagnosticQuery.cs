using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Application.Materials;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.LessonSessions;

public sealed class EfStudentDiagnosticQuery(Plus5DbContext db, TimeProvider clock) : IStudentDiagnosticQuery
{
    public async Task<StudentDiagnosticResult> ReadAsync(Guid teacherId, Guid sessionId, Guid participantId,
        Guid? activityId, int pageSize, StudentDiagnosticCursor? cursor, CancellationToken cancellationToken)
    {
        if (pageSize is < 1 or > 100) return new(StudentDiagnosticFailure.InvalidCursor);

        var ownedSessions = db.LessonSessions.AsNoTracking()
            .Where(session => session.Id == sessionId && session.TeacherAccountId == teacherId);
        if (!await ownedSessions.AnyAsync(cancellationToken)) return new(StudentDiagnosticFailure.NotFound);

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var resource = $"LessonSessionMutation:{sessionId:D}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock {resource}, 'Shared', 'Transaction', 3000;
                IF @result < 0 THROW 51503, 'Lesson diagnostic is temporarily busy.', 1;
                """, cancellationToken);

            var result = await ReadSnapshotAsync(ownedSessions, teacherId, sessionId, participantId,
                activityId, pageSize, cursor, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (SqlException exception) when (exception.Number is 1205 or 1222 or 51503)
        {
            return new(StudentDiagnosticFailure.Busy);
        }
    }

    private async Task<StudentDiagnosticResult> ReadSnapshotAsync(IQueryable<LessonSession> ownedSessions,
        Guid teacherId, Guid sessionId, Guid participantId, Guid? activityId, int pageSize,
        StudentDiagnosticCursor? cursor, CancellationToken token)
    {
        var context = await (
            from session in ownedSessions
            join participant in db.LessonSessionParticipants on session.Id equals participant.LessonSessionId
            join student in db.Students on participant.StudentId equals student.Id
            where participant.Id == participantId && participant.TeacherAccountId == teacherId
                && student.TeacherAccountId == teacherId
            select new { session.Status, session.Revision, Name = student.FirstName + " " + student.LastName })
            .SingleOrDefaultAsync(token);
        if (context is null) return new(StudentDiagnosticFailure.NotFound);
        if (cursor is { Revision: < 1 } || cursor?.Revision > context.Revision)
            return new(StudentDiagnosticFailure.InvalidCursor);

        var allActivities = db.LessonSessionActivities.AsNoTracking().Where(item => item.LessonSessionId == sessionId);
        var selectedActivities = allActivities.Where(item => activityId == null || item.Id == activityId);
        var revisionFence = cursor?.Revision ?? context.Revision;
        var attempts = from attempt in db.StudentAttempts.AsNoTracking()
                       join commit in db.LessonSessionOperations.AsNoTracking()
                           on new { attempt.LessonSessionId, attempt.OperationId } equals
                              new { commit.LessonSessionId, commit.OperationId }
                       where attempt.LessonSessionId == sessionId && attempt.LessonSessionParticipantId == participantId
                           && commit.OperationType == LessonSessionOperationType.SubmitAttempt
                           && commit.AppliedRevision <= revisionFence
                           && (activityId == null || attempt.LessonSessionActivityId == activityId)
                       select attempt;
        var activities = await selectedActivities.OrderBy(item => item.SortOrder).ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id, item.Name, item.Status,
                FeedbackVisible = item.FeedbackMode == LessonSessionFeedbackMode.Immediate || item.FeedbackReleasedAtUtc != null,
                SubmissionCount = attempts.Count(attempt => attempt.LessonSessionActivityId == item.Id),
            }).ToListAsync(token);
        if (activityId is not null && activities.Count == 0) return new(StudentDiagnosticFailure.NotFound);

        var window = cursor is null ? attempts : attempts.Where(item =>
            item.SubmittedAtUtc > cursor.SubmittedAtUtc
            || (item.SubmittedAtUtc == cursor.SubmittedAtUtc && item.Id.CompareTo(cursor.AttemptId) > 0));
        var rows = await (
            from attempt in window
            join activity in selectedActivities on attempt.LessonSessionActivityId equals activity.Id
            let feedbackVisible = activity.FeedbackMode == LessonSessionFeedbackMode.Immediate || activity.FeedbackReleasedAtUtc != null
            orderby attempt.SubmittedAtUtc, attempt.Id
            select new AttemptRow(attempt.Id, attempt.LessonSessionActivityId, attempt.MaterialUsageId,
                attempt.AssessableTaskVersionId, attempt.AttemptNumber, attempt.SubmittedAtUtc,
                attempt.SelectedOptionKey, feedbackVisible ? attempt.IsCorrect : null,
                feedbackVisible ? attempt.EarnedPoints : null, feedbackVisible ? attempt.MaxPoints : null))
            .Take(pageSize + 1).ToListAsync(token);
        var next = rows.Count > pageSize ? new StudentDiagnosticCursor(revisionFence,
            rows[pageSize - 1].SubmittedAtUtc, rows[pageSize - 1].Id) : null;
        if (next is not null) rows.RemoveAt(pageSize);

        var attemptIds = rows.Select(row => row.Id).ToArray();
        var usageIds = rows.Select(row => row.MaterialUsageId).Distinct().ToArray();
        var taskIds = rows.Select(row => row.TaskId).Distinct().ToArray();
        var visibleAttemptIds = rows.Where(row => row.IsCorrect.HasValue).Select(row => row.Id).ToArray();
        var corrections = (await db.StudentAttemptCorrections.AsNoTracking()
            .Where(item => item.LessonSessionId == sessionId && attemptIds.Contains(item.StudentAttemptId))
            .OrderBy(item => item.CorrectedAtUtc).ThenBy(item => item.Id)
            .Select(item => new CorrectionRow(item.Id, item.StudentAttemptId, item.TeacherAccountId,
                item.CorrectedAtUtc, item.Reason, item.SelectedOptionKey,
                visibleAttemptIds.Contains(item.StudentAttemptId) ? item.IsCorrect : null,
                visibleAttemptIds.Contains(item.StudentAttemptId) ? item.EarnedPoints : null))
            .ToListAsync(token)).ToLookup(item => item.AttemptId);

        var tasks = await db.AssessableTaskVersions.AsNoTracking().Where(item => taskIds.Contains(item.Id))
            .Select(item => new { item.Id, item.SortOrder, item.VersionNumber, item.Prompt, item.AuthoringPayloadJson })
            .ToDictionaryAsync(item => item.Id, token);
        var mappings = (await (
            from mapping in db.AssessableTaskVersionKnowledgeComponents.AsNoTracking()
            join component in db.KnowledgeComponents.AsNoTracking() on mapping.KnowledgeComponentId equals component.Id
            where taskIds.Contains(mapping.AssessableTaskVersionId)
            orderby component.SortOrder, component.Id
            select new { TaskId = mapping.AssessableTaskVersionId, component.Name })
            .ToListAsync(token)).ToLookup(item => item.TaskId, item => item.Name);

        var usages = db.LessonSessionActivityMaterialUsages.AsNoTracking().Where(item => item.LessonSessionId == sessionId
            && (activityId == null || item.LessonSessionActivityId == activityId));
        var initialPage = cursor is null;
        var segments = await (
            from usage in usages
            join activity in selectedActivities on usage.LessonSessionActivityId equals activity.Id
            join material in db.MaterialVersions.AsNoTracking() on usage.MaterialVersionId equals material.Id
            where usageIds.Contains(usage.Id) || (initialPage && !usages.Any(later =>
                later.LessonSessionActivityId == usage.LessonSessionActivityId
                && (later.StartedAtUtc > usage.StartedAtUtc
                    || (later.StartedAtUtc == usage.StartedAtUtc && later.Id.CompareTo(usage.Id) > 0))))
            orderby usage.StartedAtUtc, usage.Id
            select new
            {
                usage.Id, usage.LessonSessionActivityId, usage.MaterialVersionId, material.Title,
                material.VersionNumber, usage.StartedAtUtc, usage.EndedAtUtc,
                Eligible = db.LessonSessionActivityAssessableTaskVersions.Count(item =>
                    item.LessonSessionActivityId == usage.LessonSessionActivityId
                    && item.MaterialVersionId == usage.MaterialVersionId),
                Visible = activity.FeedbackMode == LessonSessionFeedbackMode.Immediate || activity.FeedbackReleasedAtUtc != null,
            }).ToListAsync(token);
        var segmentIds = segments.Select(item => item.Id).ToArray();
        var totals = await attempts.Where(item => segmentIds.Contains(item.MaterialUsageId))
            .GroupBy(item => item.MaterialUsageId)
            .Select(group => new { Id = group.Key, Count = group.Count(), Tasks = group.Select(item => item.AssessableTaskVersionId).Distinct().Count() })
            .ToDictionaryAsync(item => item.Id, token);

        var visibleSegmentIds = segments.Where(item => item.Visible).Select(item => item.Id).ToArray();
        var sourceCorrections = db.StudentAttemptCorrections.AsNoTracking().Where(item => item.LessonSessionId == sessionId);
        var segmentLatest = attempts.Where(item => visibleSegmentIds.Contains(item.MaterialUsageId)
            && !attempts.Any(later => later.MaterialUsageId == item.MaterialUsageId
                && later.AssessableTaskVersionId == item.AssessableTaskVersionId && later.AttemptNumber > item.AttemptNumber));
        var correctCounts = await segmentLatest.Where(item =>
                sourceCorrections.Where(correction => correction.StudentAttemptId == item.Id)
                    .OrderByDescending(correction => correction.CorrectedAtUtc).ThenByDescending(correction => correction.Id)
                    .Select(correction => (bool?)correction.IsCorrect).FirstOrDefault() ?? item.IsCorrect)
            .GroupBy(item => item.MaterialUsageId)
            .Select(group => new { Id = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Id, item => item.Count, token);

        var visibleActivityIds = activities.Where(item => item.FeedbackVisible).Select(item => item.Id).ToArray();
        var possibleDifficulties = (await attempts.Where(item => visibleActivityIds.Contains(item.LessonSessionActivityId)
                && taskIds.Contains(item.AssessableTaskVersionId) && item.AttemptNumber >= 2
                && !attempts.Any(later => later.LessonSessionActivityId == item.LessonSessionActivityId
                    && later.AssessableTaskVersionId == item.AssessableTaskVersionId && later.AttemptNumber > item.AttemptNumber)
                && !(sourceCorrections.Where(correction => correction.StudentAttemptId == item.Id)
                    .OrderByDescending(correction => correction.CorrectedAtUtc).ThenByDescending(correction => correction.Id)
                    .Select(correction => (bool?)correction.IsCorrect).FirstOrDefault() ?? item.IsCorrect))
            .Select(item => new { item.LessonSessionActivityId, item.AssessableTaskVersionId })
            .ToListAsync(token)).Select(item => (item.LessonSessionActivityId, item.AssessableTaskVersionId)).ToHashSet();

        var pageRows = rows.ToLookup(item => item.MaterialUsageId);
        var views = segments.Select(segment =>
        {
            var taskViews = pageRows[segment.Id].GroupBy(item => item.TaskId)
                .OrderBy(group => tasks[group.Key].SortOrder).ThenBy(group => group.Key)
                .Select(group =>
                {
                    var task = tasks[group.Key];
                    var options = task.AuthoringPayloadJson is null ? [] :
                        QuickCheckAuthoringPayloadRegistry.ReadOptions(task.AuthoringPayloadJson);
                    var history = group.OrderBy(item => item.Number).ThenBy(item => item.Id)
                        .Select(item => BuildAttempt(item, corrections[item.Id],
                            option => options.FirstOrDefault(choice => choice.Key == option)?.Text)).ToArray();
                    return new StudentDiagnosticTask(task.Id, task.VersionNumber, task.Prompt, mappings[task.Id].ToArray(),
                        segment.Visible ? possibleDifficulties.Contains((segment.LessonSessionActivityId, task.Id)) : null, history);
                }).ToArray();
            var total = totals.GetValueOrDefault(segment.Id);
            return (segment.LessonSessionActivityId, View: new StudentDiagnosticSegment(segment.Id, segment.MaterialVersionId,
                segment.Title, segment.VersionNumber, segment.StartedAtUtc, segment.EndedAtUtc, segment.Eligible,
                total?.Tasks ?? 0, total?.Count ?? 0, segment.Visible ? correctCounts.GetValueOrDefault(segment.Id) : null, taskViews));
        }).ToLookup(item => item.LessonSessionActivityId, item => item.View);

        var controlActivity = await allActivities
            .Where(item => item.Status == LessonSessionActivityStatus.InProgress || item.Status == LessonSessionActivityStatus.Paused)
            .OrderBy(item => item.Status).ThenBy(item => item.SortOrder).ThenBy(item => item.Id)
            .Select(item => (Guid?)item.Id).FirstOrDefaultAsync(token);
        var participantOrder = await db.LessonSessionParticipants.AsNoTracking()
            .Where(item => item.LessonSessionId == sessionId && item.TeacherAccountId == teacherId)
            .OrderBy(item => item.CapturedAtUtc).ThenBy(item => item.Id).Select(item => item.Id).ToListAsync(token);
        var position = participantOrder.IndexOf(participantId);
        return new(StudentDiagnosticFailure.None, new StudentDiagnosticPage(sessionId,
            context.Status.ToString(), context.Revision, clock.GetUtcNow(), participantId, context.Name, activityId, controlActivity,
            position > 0 ? participantOrder[position - 1] : null,
            position + 1 < participantOrder.Count ? participantOrder[position + 1] : null, position + 1, participantOrder.Count,
            activities.Select(item => new StudentDiagnosticActivity(item.Id, item.Name, item.Status.ToString(),
                item.FeedbackVisible, item.SubmissionCount, views[item.Id].ToArray())).ToArray()), next);
    }

    private static StudentDiagnosticAttempt BuildAttempt(AttemptRow item,
        IEnumerable<CorrectionRow> corrections, Func<string, string?> optionText)
    {
        var original = new StudentDiagnosticAnswer(item.Option, optionText(item.Option),
            item.IsCorrect, item.EarnedPoints, item.MaxPoints);
        var effective = original;
        var history = new List<StudentDiagnosticCorrection>();
        foreach (var correction in corrections)
        {
            var revised = new StudentDiagnosticAnswer(correction.Option, optionText(correction.Option),
                correction.IsCorrect, correction.EarnedPoints, item.MaxPoints);
            history.Add(new(correction.Id, correction.ActorId, correction.CorrectedAtUtc, correction.Reason, effective, revised));
            effective = revised;
        }

        return new(item.Id, item.Number, item.SubmittedAtUtc, original, effective, history);
    }

    private sealed record AttemptRow(Guid Id, Guid ActivityId, Guid MaterialUsageId, Guid TaskId,
        int Number, DateTimeOffset SubmittedAtUtc, string Option, bool? IsCorrect, decimal? EarnedPoints, decimal? MaxPoints);

    private sealed record CorrectionRow(Guid Id, Guid AttemptId, Guid ActorId, DateTimeOffset CorrectedAtUtc,
        string Reason, string Option, bool? IsCorrect, decimal? EarnedPoints);
}
