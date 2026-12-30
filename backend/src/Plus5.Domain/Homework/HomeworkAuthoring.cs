namespace Plus5.Domain.Homework;

public sealed class HomeworkContentItem
{
    private HomeworkContentItem() { }

    internal HomeworkContentItem(HomeworkAssignment assignment, int position, Guid version, Guid? task)
    {
        if (version == Guid.Empty || task == Guid.Empty) throw new ArgumentException("Missing version.");
        TeacherAccountId = assignment.TeacherAccountId;
        AssignmentId = assignment.Id;
        Position = position;
        MaterialVersionId = version;
        AssessableTaskVersionId = task;
    }

    public Guid TeacherAccountId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public int Position { get; private set; }
    public Guid MaterialVersionId { get; private set; }
    public Guid? AssessableTaskVersionId { get; private set; }
}

public sealed class HomeworkDeadlineChange
{
    private HomeworkDeadlineChange() { }

    internal HomeworkDeadlineChange(HomeworkAssignment assignment, DateTimeOffset? previous, string reason)
    {
        TeacherAccountId = assignment.TeacherAccountId;
        AssignmentId = assignment.Id;
        Revision = assignment.Revision;
        ChangedAtUtc = assignment.ChangedAtUtc;
        PreviousDueAtUtc = previous;
        NewDueAtUtc = assignment.DueAtUtc;
        Reason = reason;
    }

    public Guid TeacherAccountId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public int Revision { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public DateTimeOffset? PreviousDueAtUtc { get; private set; }
    public DateTimeOffset? NewDueAtUtc { get; private set; }
    public string Reason { get; private set; } = string.Empty;
}

public sealed class HomeworkOperation
{
    private HomeworkOperation() { }

    public HomeworkOperation(HomeworkAssignment assignment, Guid operationId, string command, string fingerprint,
        DateTimeOffset now, Guid? originalId)
    {
        TeacherAccountId = assignment.TeacherAccountId;
        AssignmentId = assignment.Id;
        OperationId = operationId;
        Command = command;
        Fingerprint = fingerprint;
        RecordedAtUtc = now;
        Revision = assignment.Revision;
        OriginalId = originalId;
    }

    public Guid TeacherAccountId { get; private set; }
    public Guid OperationId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid? OriginalId { get; private set; }
    public string Command { get; private set; } = string.Empty;
    public string Fingerprint { get; private set; } = string.Empty;
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public int Revision { get; private set; }
}
