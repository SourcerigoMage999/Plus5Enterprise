using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;
using Plus5.Infrastructure.Persistence;

namespace Plus5.Infrastructure.LessonSessions;

internal static class LessonOperationalAccuracy
{
    public static IQueryable<AccuracyCount> Count(Plus5DbContext db, IQueryable<StudentAttempt> attempts,
        IQueryable<StudentAttemptCorrection> corrections)
    {
        var lastAttempts = attempts.Where(item => !attempts.Any(later =>
            later.LessonSessionParticipantId == item.LessonSessionParticipantId
            && later.LessonSessionActivityId == item.LessonSessionActivityId && later.MaterialUsageId == item.MaterialUsageId
            && later.AssessableTaskVersionId == item.AssessableTaskVersionId && later.AttemptNumber > item.AttemptNumber));
        var latestCorrections = corrections.Where(item => !corrections.Any(later => later.StudentAttemptId == item.StudentAttemptId
            && (later.CorrectedAtUtc > item.CorrectedAtUtc
                || (later.CorrectedAtUtc == item.CorrectedAtUtc && later.Id.CompareTo(item.Id) > 0))));

        return from attempt in lastAttempts
               join activity in db.LessonSessionActivities.AsNoTracking() on attempt.LessonSessionActivityId equals activity.Id
               join correction in latestCorrections on attempt.Id equals correction.StudentAttemptId into applied
               from correction in applied.DefaultIfEmpty()
               let hidden = activity.FeedbackMode == LessonSessionFeedbackMode.Deferred && activity.FeedbackReleasedAtUtc == null
               group !hidden && (correction == null ? attempt.IsCorrect : correction.IsCorrect)
                   by new { attempt.LessonSessionId, attempt.LessonSessionParticipantId, Hidden = hidden } into observations
               select new AccuracyCount(observations.Key.LessonSessionId, observations.Key.LessonSessionParticipantId,
                   observations.Key.Hidden, observations.LongCount(), observations.LongCount(correct => correct));
    }

    public static LiveSummaryAccuracy Summarize(IEnumerable<AccuracyCount> scope)
    {
        long evaluated = 0;
        long correct = 0;
        foreach (var row in scope)
        {
            if (row.Hidden) return new("HiddenPendingFeedback");
            evaluated += row.Observations;
            correct += row.Correct;
        }

        return evaluated == 0 ? new("NotAvailable") : new("Available", evaluated, correct, 100m * correct / evaluated);
    }

    internal sealed record AccuracyCount(Guid SessionId, Guid ParticipantId, bool Hidden, long Observations, long Correct);
}
