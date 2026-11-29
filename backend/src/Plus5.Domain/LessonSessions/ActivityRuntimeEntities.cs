namespace Plus5.Domain.LessonSessions;

public sealed class LessonSessionParticipant
{
    private LessonSessionParticipant() { }

    public LessonSessionParticipant(Guid id, Guid lessonSessionId, Guid teacherAccountId,
        Guid studentId, DateTimeOffset capturedAtUtc)
    {
        Required(id, nameof(id));
        Required(lessonSessionId, nameof(lessonSessionId));
        Required(teacherAccountId, nameof(teacherAccountId));
        Required(studentId, nameof(studentId));
        Utc(capturedAtUtc, nameof(capturedAtUtc));
        Id = id;
        LessonSessionId = lessonSessionId;
        TeacherAccountId = teacherAccountId;
        StudentId = studentId;
        CapturedAtUtc = capturedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid TeacherAccountId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateTimeOffset CapturedAtUtc { get; private set; }

    private static void Required(Guid value, string name)
    {
        if (value == Guid.Empty) throw new ArgumentException("Identifier is required.", name);
    }
    private static void Utc(DateTimeOffset value, string name)
    {
        if (value.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}

public sealed class LessonSessionActivityMaterialUsage
{
    private LessonSessionActivityMaterialUsage() { }

    public LessonSessionActivityMaterialUsage(Guid id, Guid lessonSessionId,
        Guid lessonSessionActivityId, Guid materialVersionId, DateTimeOffset startedAtUtc)
    {
        if (id == Guid.Empty || lessonSessionId == Guid.Empty
            || lessonSessionActivityId == Guid.Empty || materialVersionId == Guid.Empty)
            throw new ArgumentException("Identifier is required.");
        Utc(startedAtUtc, nameof(startedAtUtc));
        Id = id;
        LessonSessionId = lessonSessionId;
        LessonSessionActivityId = lessonSessionActivityId;
        MaterialVersionId = materialVersionId;
        StartedAtUtc = startedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid LessonSessionActivityId { get; private set; }
    public Guid MaterialVersionId { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? EndedAtUtc { get; private set; }

    public void End(DateTimeOffset endedAtUtc)
    {
        Utc(endedAtUtc, nameof(endedAtUtc));
        if (EndedAtUtc.HasValue || endedAtUtc < StartedAtUtc)
            throw new InvalidOperationException("Material usage cannot be ended.");
        EndedAtUtc = endedAtUtc;
    }

    private static void Utc(DateTimeOffset value, string name)
    {
        if (value.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}

public sealed class StudentAttempt
{
    public const int SelectedOptionKeyMaxLength = 1;
    public const int RequestHashMaxLength = 64;
    public const int ResponseTimeSourceMaxLength = 40;
    private StudentAttempt() { }

    public StudentAttempt(Guid id, Guid lessonSessionId, Guid lessonSessionActivityId,
        Guid lessonSessionParticipantId, Guid studentId, Guid materialUsageId,
        Guid materialVersionId, Guid assessableTaskVersionId, int attemptNumber,
        string selectedOptionKey, bool isCorrect, decimal earnedPoints, decimal maxPoints,
        Guid operationId, string requestHash, DateTimeOffset submittedAtUtc,
        int? responseTimeMilliseconds = null, string? responseTimeSource = null)
    {
        if (id == Guid.Empty || lessonSessionId == Guid.Empty || lessonSessionActivityId == Guid.Empty
            || lessonSessionParticipantId == Guid.Empty || studentId == Guid.Empty
            || materialUsageId == Guid.Empty || materialVersionId == Guid.Empty
            || assessableTaskVersionId == Guid.Empty || operationId == Guid.Empty)
            throw new ArgumentException("Identifier is required.");
        if (attemptNumber is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(attemptNumber));
        var option = selectedOptionKey?.Trim().ToUpperInvariant();
        if (option is null || option.Length != 1 || option[0] is < 'A' or > 'H')
            throw new ArgumentException("Selected option key is invalid.", nameof(selectedOptionKey));
        if (maxPoints <= 0 || earnedPoints < 0 || earnedPoints > maxPoints)
            throw new ArgumentOutOfRangeException(nameof(earnedPoints));
        var hash = requestHash?.Trim().ToUpperInvariant();
        if (hash is null || hash.Length != RequestHashMaxLength || hash.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("Request hash is invalid.", nameof(requestHash));
        if (responseTimeMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(responseTimeMilliseconds));
        var source = responseTimeSource?.Trim();
        if (responseTimeMilliseconds.HasValue != !string.IsNullOrEmpty(source)
            || source?.Length > ResponseTimeSourceMaxLength)
            throw new ArgumentException("Response time metadata is invalid.", nameof(responseTimeSource));
        Utc(submittedAtUtc, nameof(submittedAtUtc));
        Id = id;
        LessonSessionId = lessonSessionId;
        LessonSessionActivityId = lessonSessionActivityId;
        LessonSessionParticipantId = lessonSessionParticipantId;
        StudentId = studentId;
        MaterialUsageId = materialUsageId;
        MaterialVersionId = materialVersionId;
        AssessableTaskVersionId = assessableTaskVersionId;
        AttemptNumber = attemptNumber;
        SelectedOptionKey = option;
        IsCorrect = isCorrect;
        EarnedPoints = earnedPoints;
        MaxPoints = maxPoints;
        ResponseTimeMilliseconds = responseTimeMilliseconds;
        ResponseTimeSource = source;
        SubmittedAtUtc = submittedAtUtc;
        OperationId = operationId;
        RequestHash = hash;
    }

    public Guid Id { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid LessonSessionActivityId { get; private set; }
    public Guid LessonSessionParticipantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid MaterialUsageId { get; private set; }
    public Guid MaterialVersionId { get; private set; }
    public Guid AssessableTaskVersionId { get; private set; }
    public int AttemptNumber { get; private set; }
    public string SelectedOptionKey { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public decimal EarnedPoints { get; private set; }
    public decimal MaxPoints { get; private set; }
    public int? ResponseTimeMilliseconds { get; private set; }
    public string? ResponseTimeSource { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public Guid OperationId { get; private set; }
    public string RequestHash { get; private set; } = string.Empty;

    private static void Utc(DateTimeOffset value, string name)
    {
        if (value.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", name);
    }
}

public sealed class StudentAttemptCorrection
{
    public const int ReasonMaxLength = 500;
    private StudentAttemptCorrection() { }

    public StudentAttemptCorrection(Guid id, Guid studentAttemptId, Guid lessonSessionId,
        Guid teacherAccountId, Guid operationId, string selectedOptionKey, bool isCorrect,
        decimal earnedPoints, string reason, DateTimeOffset correctedAtUtc)
    {
        if (id == Guid.Empty || studentAttemptId == Guid.Empty || lessonSessionId == Guid.Empty
            || teacherAccountId == Guid.Empty || operationId == Guid.Empty)
            throw new ArgumentException("Identifier is required.");
        var option = selectedOptionKey?.Trim().ToUpperInvariant();
        if (option is null || option.Length != 1 || option[0] is < 'A' or > 'H')
            throw new ArgumentException("Selected option key is invalid.", nameof(selectedOptionKey));
        if (earnedPoints is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(earnedPoints));
        var normalizedReason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedReason) || normalizedReason.Length > ReasonMaxLength)
            throw new ArgumentException("Correction reason is required.", nameof(reason));
        if (correctedAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", nameof(correctedAtUtc));
        Id = id;
        StudentAttemptId = studentAttemptId;
        LessonSessionId = lessonSessionId;
        TeacherAccountId = teacherAccountId;
        OperationId = operationId;
        SelectedOptionKey = option;
        IsCorrect = isCorrect;
        EarnedPoints = earnedPoints;
        Reason = normalizedReason;
        CorrectedAtUtc = correctedAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid StudentAttemptId { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid TeacherAccountId { get; private set; }
    public Guid OperationId { get; private set; }
    public string SelectedOptionKey { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public decimal EarnedPoints { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset CorrectedAtUtc { get; private set; }
}

public sealed class LessonSessionActivityAuditEvent
{
    public const int ActionMaxLength = 80;
    public const int ReasonMaxLength = 500;
    private LessonSessionActivityAuditEvent() { }

    public LessonSessionActivityAuditEvent(Guid id, Guid lessonSessionId,
        Guid lessonSessionActivityId, Guid teacherAccountId, Guid operationId, string action,
        LessonSessionActivityStatus? oldStatus, LessonSessionActivityStatus newStatus,
        DateTimeOffset occurredAtUtc, string? reason = null)
    {
        if (id == Guid.Empty || lessonSessionId == Guid.Empty || lessonSessionActivityId == Guid.Empty
            || teacherAccountId == Guid.Empty || operationId == Guid.Empty)
            throw new ArgumentException("Identifier is required.");
        var normalizedAction = action?.Trim();
        var normalizedReason = reason?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedAction) || normalizedAction.Length > ActionMaxLength)
            throw new ArgumentException("Action is required.", nameof(action));
        if (normalizedReason?.Length > ReasonMaxLength) throw new ArgumentOutOfRangeException(nameof(reason));
        if (oldStatus.HasValue && !Enum.IsDefined(oldStatus.Value) || !Enum.IsDefined(newStatus))
            throw new ArgumentOutOfRangeException(nameof(newStatus));
        if (occurredAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Timestamp must be UTC.", nameof(occurredAtUtc));
        Id = id;
        LessonSessionId = lessonSessionId;
        LessonSessionActivityId = lessonSessionActivityId;
        TeacherAccountId = teacherAccountId;
        OperationId = operationId;
        Action = normalizedAction;
        OldStatus = oldStatus;
        NewStatus = newStatus;
        Reason = string.IsNullOrWhiteSpace(normalizedReason) ? null : normalizedReason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid LessonSessionId { get; private set; }
    public Guid LessonSessionActivityId { get; private set; }
    public Guid TeacherAccountId { get; private set; }
    public Guid OperationId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public LessonSessionActivityStatus? OldStatus { get; private set; }
    public LessonSessionActivityStatus NewStatus { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
}
