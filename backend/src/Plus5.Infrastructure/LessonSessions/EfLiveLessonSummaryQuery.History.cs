using Microsoft.EntityFrameworkCore;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;

namespace Plus5.Infrastructure.LessonSessions;

public sealed partial class EfLiveLessonSummaryQuery
{
    private IQueryable<TransitionRow> TransitionRows(Guid sessionId) =>
        from entry in db.LessonSessionActivityAuditEvents.AsNoTracking()
        join operation in db.LessonSessionOperations.AsNoTracking()
            on new { entry.LessonSessionId, entry.OperationId } equals new { operation.LessonSessionId, operation.OperationId }
        where entry.LessonSessionId == sessionId && entry.OldStatus.HasValue && entry.OldStatus != entry.NewStatus
        select new TransitionRow
        {
            ActivityId = entry.LessonSessionActivityId, Revision = operation.AppliedRevision, Id = entry.Id,
            At = entry.OccurredAtUtc, Action = entry.Action, OldStatus = entry.OldStatus, NewStatus = entry.NewStatus,
        };

    private async Task<LiveSummaryActivityHistory> ReadHistoryAsync(ActivityRow activity, IQueryable<TransitionRow> transitions,
        IQueryable<StudentAttempt> attempts, int page, CancellationToken token)
    {
        var skip = Offset(page);
        var usages = db.LessonSessionActivityMaterialUsages.AsNoTracking()
            .Where(item => item.LessonSessionActivityId == activity.Id);
        var attachments = db.LessonActivityMaterialVersions.AsNoTracking()
            .Where(item => item.LessonActivityId == activity.SourceId);

        var planned = await (
            from attachment in attachments
            join version in db.MaterialVersions.AsNoTracking() on attachment.MaterialVersionId equals version.Id into history
            from version in history.DefaultIfEmpty()
            orderby attachment.MaterialVersionId
            select new LiveSummaryPlannedMaterial(attachment.MaterialVersionId, version.Title, (int?)version.VersionNumber,
                usages.Any(item => item.MaterialVersionId == attachment.MaterialVersionId)))
            .Skip(skip).Take(PageSize + 1).ToListAsync(token);
        var segments = await (
            from usage in usages
            join version in db.MaterialVersions.AsNoTracking() on usage.MaterialVersionId equals version.Id into history
            from version in history.DefaultIfEmpty()
            orderby usage.StartedAtUtc, usage.EndedAtUtc == null, usage.EndedAtUtc, usage.Id
            select new LiveSummaryMaterialUsage(usage.Id, usage.MaterialVersionId, version.Title, (int?)version.VersionNumber,
                usage.StartedAtUtc, usage.EndedAtUtc, activity.Origin == LessonSessionActivityOrigin.AdHoc ? "AdHoc"
                    : attachments.Any(item => item.MaterialVersionId == usage.MaterialVersionId)
                        ? "MatchesPlannedExactVersion" : "AdditionalOrReplacementVersion"))
            .Skip(skip).Take(PageSize + 1).ToListAsync(token);

        var versions = attempts.Select(item => new { item.MaterialUsageId, item.AssessableTaskVersionId }).Distinct();
        var tasks = await (
            from reference in versions
            join usage in usages on reference.MaterialUsageId equals usage.Id
            join task in db.AssessableTaskVersions.AsNoTracking() on reference.AssessableTaskVersionId equals task.Id
            orderby usage.StartedAtUtc, usage.EndedAtUtc == null, usage.EndedAtUtc, usage.Id, task.SortOrder, task.Id
            select new LiveSummaryTaskReference(usage.Id, task.Id, task.VersionNumber))
            .Skip(skip).Take(PageSize + 1).ToListAsync(token);
        var events = await transitions.Where(item => item.ActivityId == activity.Id)
            .OrderBy(item => item.Revision).ThenBy(item => item.Id).Skip(skip).Take(PageSize + 1)
            .Select(item => new LiveSummaryTransition(item.Revision, item.At, item.Action)).ToListAsync(token);

        return new(activity.Id, Page(events), Page(planned), Page(segments), Page(tasks));
    }

    private static async Task<Dictionary<Guid, ActivityTiming>> ReadTimingAsync(IReadOnlyCollection<ActivityRow> timeline,
        IQueryable<TransitionRow> transitions, DateTimeOffset? end, CancellationToken token)
    {
        var timing = timeline.ToDictionary(item => item.Id, item => new ActivityTiming(item));
        var startOrder = 0;
        await foreach (var transition in transitions.OrderBy(item => item.Revision).ThenBy(item => item.Id)
            .AsAsyncEnumerable().WithCancellation(token))
        {
            var activity = timing[transition.ActivityId];
            if (transition.Action == "START") activity.StartOrder = ++startOrder;
            activity.Apply(transition);
        }

        foreach (var activity in timing.Values) activity.SetAsOf(end);
        return timing;
    }

    private static LiveSummaryTime BuildTime(DateTimeOffset start, DateTimeOffset? end, int target,
        IReadOnlyDictionary<Guid, PlanActivity> plan, IReadOnlyCollection<ActivityRow> timeline,
        IReadOnlyDictionary<Guid, ActivityTiming> timing)
    {
        long? elapsed = end.HasValue && end >= start ? (long)(end.Value - start).TotalSeconds : null;
        long? plannedRemaining = 0;
        var adHocRemaining = 0;
        long? totalActive = null;
        var anyUnmeasurableStart = false;
        foreach (var item in timeline)
        {
            var active = timing[item.Id].ActiveSeconds;
            if (item.StartedAt.HasValue)
            {
                anyUnmeasurableStart |= !active.HasValue;
                totalActive = (totalActive ?? 0) + (active ?? 0);
            }

            var waiting = item.Status is LessonSessionActivityStatus.Pending or LessonSessionActivityStatus.Paused;
            if (item.Origin == LessonSessionActivityOrigin.AdHoc)
            {
                if (waiting) adHocRemaining += item.DurationMinutes;
                continue;
            }

            if (!plan.TryGetValue(item.SourceId ?? Guid.Empty, out var baseline)) continue;
            var plannedSeconds = baseline.DurationMinutes * 60L;
            if (waiting) plannedRemaining += plannedSeconds;
            if (item.Status == LessonSessionActivityStatus.InProgress)
                plannedRemaining += active.HasValue ? Math.Max(0, plannedSeconds - active.Value) : null;
        }

        return new(target, plan.Values.Sum(item => item.DurationMinutes), elapsed,
            elapsed.HasValue ? Math.Max(0, elapsed.Value - target * 60L) : null,
            plannedRemaining, adHocRemaining, anyUnmeasurableStart ? null : totalActive);
    }

    private sealed class TransitionRow
    {
        public Guid Id { get; init; }
        public Guid ActivityId { get; init; }
        public long Revision { get; init; }
        public DateTimeOffset At { get; init; }
        public string Action { get; init; } = string.Empty;
        public LessonSessionActivityStatus? OldStatus { get; init; }
        public LessonSessionActivityStatus NewStatus { get; init; }
    }

    private sealed class ActivityTiming(ActivityRow activity)
    {
        private LessonSessionActivityStatus _status = LessonSessionActivityStatus.Pending;
        private DateTimeOffset? _lastTransition;
        private DateTimeOffset? _openAt;
        private long _activeTicks;
        private bool _valid = true;

        public int? StartOrder { get; set; }
        public long? ActiveSeconds { get; private set; }

        public void Apply(TransitionRow entry)
        {
            if (!_valid) return;
            if (entry.OldStatus != _status || entry.At < _lastTransition
                || !IsTransition(entry) || (entry.Action == "START" && entry.At != activity.StartedAt))
            {
                _valid = false;
                return;
            }

            if (_openAt is { } opened) _activeTicks += (entry.At - opened).Ticks;
            _openAt = entry.NewStatus == LessonSessionActivityStatus.InProgress ? entry.At : null;
            _status = entry.NewStatus;
            _lastTransition = entry.At;
        }

        public void SetAsOf(DateTimeOffset? end)
        {
            if (!_valid || !StartOrder.HasValue || !activity.StartedAt.HasValue || _status != activity.Status
                || (activity.CompletedAt.HasValue && activity.CompletedAt != _lastTransition)
                || (activity.PausedAt.HasValue && activity.PausedAt != _lastTransition)
                || !end.HasValue || end < _lastTransition) return;

            var ticks = _activeTicks + (_openAt is { } open ? (end.Value - open).Ticks : 0);
            ActiveSeconds = ticks / TimeSpan.TicksPerSecond;
        }

        private static bool IsTransition(TransitionRow entry) => (entry.Action, entry.OldStatus, entry.NewStatus) switch
        {
            ("START", LessonSessionActivityStatus.Pending, LessonSessionActivityStatus.InProgress) => true,
            ("PAUSE", LessonSessionActivityStatus.InProgress, LessonSessionActivityStatus.Paused) => true,
            ("RESUME", LessonSessionActivityStatus.Paused, LessonSessionActivityStatus.InProgress) => true,
            ("COMPLETE", LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused, LessonSessionActivityStatus.Completed) => true,
            ("PARTIAL", LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused, LessonSessionActivityStatus.Partial) => true,
            ("SKIP", LessonSessionActivityStatus.Pending or LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused,
                LessonSessionActivityStatus.Skipped) => true,
            _ => false,
        };
    }
}
