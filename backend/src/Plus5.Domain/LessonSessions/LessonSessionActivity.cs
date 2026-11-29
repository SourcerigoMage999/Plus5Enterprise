using Plus5.Domain.LessonPlanning;

namespace Plus5.Domain.LessonSessions;

public sealed class LessonSessionActivity
{
    public const int StatusReasonMaxLength = 500;
    private LessonSessionActivity() { }

    public LessonSessionActivity(Guid id, Guid lessonSessionId, Guid? sourceLessonActivityId,
        LessonSessionActivityOrigin origin, int sortOrder, Guid? knowledgeBlockVersionId,
        string name, LessonActivityPurpose purpose, int durationMinutes,
        LessonActivityWorkMode workMode, string? description, string? purposeDescription,
        string? teacherInstructions, string? studentInstructions, string? notes,
        bool showTeacherInstructionsOnBoard, bool showStudentInstructionsOnBoard,
        bool showProgressOnBoard)
    {
        if (id == Guid.Empty || lessonSessionId == Guid.Empty) throw new ArgumentException("Identifier is required.");
        if (sourceLessonActivityId == Guid.Empty || knowledgeBlockVersionId == Guid.Empty)
            throw new ArgumentException("Optional identifier is invalid.");
        if (!Enum.IsDefined(origin) || !Enum.IsDefined(purpose) || !Enum.IsDefined(workMode))
            throw new ArgumentOutOfRangeException(nameof(origin));
        if (origin == LessonSessionActivityOrigin.Planned != sourceLessonActivityId.HasValue)
            throw new ArgumentException("Planned runtime activity requires source activity; ad-hoc activity must not have one.");
        ArgumentOutOfRangeException.ThrowIfNegative(sortOrder);
        if (durationMinutes is < 1 or > 480) throw new ArgumentOutOfRangeException(nameof(durationMinutes));

        Id = id;
        LessonSessionId = lessonSessionId;
        SourceLessonActivityId = sourceLessonActivityId;
        Origin = origin;
        SortOrder = sortOrder;
        Status = LessonSessionActivityStatus.Pending;
        FeedbackMode = LessonSessionFeedbackMode.Immediate;
        KnowledgeBlockVersionId = knowledgeBlockVersionId;
        Name = Required(name, LessonActivity.NameMaxLength, nameof(name));
        Purpose = purpose;
        DurationMinutes = durationMinutes;
        WorkMode = workMode;
        Description = Optional(description, LessonActivity.DescriptionMaxLength, nameof(description));
        PurposeDescription = Optional(purposeDescription, LessonActivity.PurposeDescriptionMaxLength, nameof(purposeDescription));
        TeacherInstructions = Optional(teacherInstructions, LessonActivity.InstructionsMaxLength, nameof(teacherInstructions));
        StudentInstructions = Optional(studentInstructions, LessonActivity.InstructionsMaxLength, nameof(studentInstructions));
        Notes = Optional(notes, LessonActivity.NotesMaxLength, nameof(notes));
        ShowTeacherInstructionsOnBoard = showTeacherInstructionsOnBoard;
        ShowStudentInstructionsOnBoard = showStudentInstructionsOnBoard;
        ShowProgressOnBoard = showProgressOnBoard;
    }

    public Guid Id { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid? SourceLessonActivityId { get; private set; }
    public LessonSessionActivityOrigin Origin { get; private set; }
    public int SortOrder { get; private set; }
    public LessonSessionActivityStatus Status { get; private set; }
    public Guid? KnowledgeBlockVersionId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public LessonActivityPurpose Purpose { get; private set; }
    public int DurationMinutes { get; private set; }
    public LessonActivityWorkMode WorkMode { get; private set; }
    public string? Description { get; private set; }
    public string? PurposeDescription { get; private set; }
    public string? TeacherInstructions { get; private set; }
    public string? StudentInstructions { get; private set; }
    public string? Notes { get; private set; }
    public bool ShowTeacherInstructionsOnBoard { get; private set; }
    public bool ShowStudentInstructionsOnBoard { get; private set; }
    public bool ShowProgressOnBoard { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? PausedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public string? StatusReason { get; private set; }
    public LessonSessionFeedbackMode FeedbackMode { get; private set; }
    public DateTimeOffset? FeedbackReleasedAtUtc { get; private set; }
    public Guid? CurrentMaterialVersionId { get; private set; }
    public Guid? CurrentAssessableTaskVersionId { get; private set; }

    public void MoveTo(int sortOrder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sortOrder);
        SortOrder = sortOrder;
    }

    public void Start(DateTimeOffset startedAtUtc, LessonSessionFeedbackMode feedbackMode)
    {
        if (Status != LessonSessionActivityStatus.Pending)
            throw new InvalidOperationException("Only a pending activity can start.");
        Utc(startedAtUtc, nameof(startedAtUtc));
        if (!Enum.IsDefined(feedbackMode)) throw new ArgumentOutOfRangeException(nameof(feedbackMode));
        Status = LessonSessionActivityStatus.InProgress;
        StartedAtUtc = startedAtUtc;
        FeedbackMode = feedbackMode;
    }

    public void Pause(DateTimeOffset pausedAtUtc)
    {
        if (Status != LessonSessionActivityStatus.InProgress)
            throw new InvalidOperationException("Only an in-progress activity can pause.");
        Utc(pausedAtUtc, nameof(pausedAtUtc));
        Status = LessonSessionActivityStatus.Paused;
        PausedAtUtc = pausedAtUtc;
    }

    public void Resume(DateTimeOffset resumedAtUtc)
    {
        if (Status != LessonSessionActivityStatus.Paused)
            throw new InvalidOperationException("Only a paused activity can resume.");
        Utc(resumedAtUtc, nameof(resumedAtUtc));
        Status = LessonSessionActivityStatus.InProgress;
        PausedAtUtc = null;
    }

    public void Finish(LessonSessionActivityStatus terminalStatus, string? reason,
        DateTimeOffset completedAtUtc)
    {
        if (terminalStatus is not (LessonSessionActivityStatus.Completed
            or LessonSessionActivityStatus.Partial or LessonSessionActivityStatus.Skipped))
            throw new ArgumentOutOfRangeException(nameof(terminalStatus));
        if (terminalStatus == LessonSessionActivityStatus.Skipped)
        {
            if (Status is not (LessonSessionActivityStatus.Pending
                or LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused))
                throw new InvalidOperationException("Activity cannot be skipped from its current state.");
        }
        else if (Status is not (LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused))
        {
            throw new InvalidOperationException("Activity cannot finish from its current state.");
        }

        Utc(completedAtUtc, nameof(completedAtUtc));
        var normalizedReason = Optional(reason, StatusReasonMaxLength, nameof(reason));
        if (terminalStatus is LessonSessionActivityStatus.Partial or LessonSessionActivityStatus.Skipped
            && normalizedReason is null)
            throw new ArgumentException("Partial and skipped activities require a reason.", nameof(reason));
        Status = terminalStatus;
        StatusReason = normalizedReason;
        CompletedAtUtc = completedAtUtc;
        PausedAtUtc = null;
    }

    public void SelectTask(Guid materialVersionId, Guid assessableTaskVersionId)
    {
        if (Status is not (LessonSessionActivityStatus.InProgress or LessonSessionActivityStatus.Paused))
            throw new InvalidOperationException("A task can be selected only in an active activity.");
        if (materialVersionId == Guid.Empty || assessableTaskVersionId == Guid.Empty)
            throw new ArgumentException("Identifiers are required.");
        CurrentMaterialVersionId = materialVersionId;
        CurrentAssessableTaskVersionId = assessableTaskVersionId;
    }

    public void ClearSelectedTask(Guid materialVersionId)
    {
        if (materialVersionId == Guid.Empty) throw new ArgumentException("Identifier is required.", nameof(materialVersionId));
        CurrentMaterialVersionId = materialVersionId;
        CurrentAssessableTaskVersionId = null;
    }

    public void ReleaseFeedback(DateTimeOffset releasedAtUtc)
    {
        if (FeedbackMode != LessonSessionFeedbackMode.Deferred || FeedbackReleasedAtUtc.HasValue)
            throw new InvalidOperationException("Deferred feedback cannot be released.");
        Utc(releasedAtUtc, nameof(releasedAtUtc));
        FeedbackReleasedAtUtc = releasedAtUtc;
    }

    private static string Required(string? value, int maximum, string name)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > maximum)
            throw new ArgumentException("A required bounded value is invalid.", name);
        return normalized;
    }

    private static string? Optional(string? value, int maximum, string name)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrEmpty(normalized)) return null;
        if (normalized.Length > maximum) throw new ArgumentOutOfRangeException(name);
        return normalized;
    }

    private static void Utc(DateTimeOffset value, string name)
    {
        if (value.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}

public enum LessonSessionActivityOrigin { Planned = 1, AdHoc = 2 }
public enum LessonSessionActivityStatus
{
    Pending = 1,
    InProgress = 2,
    Paused = 3,
    Completed = 4,
    Partial = 5,
    Skipped = 6,
}
public enum LessonSessionFeedbackMode { Immediate = 1, Deferred = 2 }
