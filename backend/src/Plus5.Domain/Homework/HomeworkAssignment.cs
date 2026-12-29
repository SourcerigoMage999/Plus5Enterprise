namespace Plus5.Domain.Homework;

public enum HomeworkStatus { Draft = 1, Active, Closed, Cancelled }

public sealed class HomeworkAssignment
{
    private HomeworkAssignment() { }

    public HomeworkAssignment(Guid teacherAccountId, string title, DateTimeOffset createdAtUtc,
        Guid? groupId = null, Guid? sourceLessonSessionId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (teacherAccountId == Guid.Empty || title.Trim().Length > 200 || groupId == Guid.Empty ||
            sourceLessonSessionId == Guid.Empty || createdAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Invalid assignment context.");

        Id = Guid.NewGuid();
        TeacherAccountId = teacherAccountId;
        Title = title.Trim();
        CreatedAtUtc = ChangedAtUtc = createdAtUtc;
        GroupId = groupId;
        SourceLessonSessionId = sourceLessonSessionId;
    }

    public Guid Id { get; private set; }
    public Guid TeacherAccountId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public Guid? GroupId { get; private set; }
    public Guid? SourceLessonSessionId { get; private set; }
    public HomeworkStatus Status { get; private set; } = HomeworkStatus.Draft;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ChangedAtUtc { get; private set; }
    public DateTimeOffset? AssignedAtUtc { get; private set; }
    public DateTimeOffset? DueAtUtc { get; private set; }
    public int Revision { get; private set; } = 1;
    public ICollection<HomeworkAssignmentRecipient> Recipients { get; private set; } = [];

    public void SelectStudent(Guid studentId)
    {
        if (Status != HomeworkStatus.Draft || studentId == Guid.Empty ||
            (GroupId == null && Recipients.Count > 0) || Recipients.Any(r => r.StudentId == studentId))
            throw new InvalidOperationException("Invalid recipient.");
        Recipients.Add(new HomeworkAssignmentRecipient(this, studentId));
    }

    public void Activate(DateTimeOffset assigned, DateTimeOffset? due)
    {
        if (Status != HomeworkStatus.Draft || Recipients.Count == 0 || assigned < CreatedAtUtc ||
            assigned.Offset != TimeSpan.Zero || due <= assigned || (due.HasValue && due.Value.Offset != TimeSpan.Zero))
            throw new InvalidOperationException("Invalid activation.");
        AssignedAtUtc = ChangedAtUtc = assigned;
        DueAtUtc = due;
        Status = HomeworkStatus.Active;
        Revision++;
    }
}

public sealed class HomeworkAssignmentRecipient
{
    private HomeworkAssignmentRecipient() { }
    internal HomeworkAssignmentRecipient(HomeworkAssignment assignment, Guid studentId)
    {
        TeacherAccountId = assignment.TeacherAccountId;
        AssignmentId = assignment.Id;
        StudentId = studentId;
    }
    public Guid TeacherAccountId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public HomeworkSubmission? Submission { get; private set; }
}

public sealed class HomeworkSubmission
{
    private HomeworkSubmission() { }

    public HomeworkSubmission(HomeworkAssignment assignment, Guid studentId, DateTimeOffset? submitted,
        DateTimeOffset? reviewed)
    {
        if (assignment.Status != HomeworkStatus.Active || !assignment.Recipients.Any(r => r.StudentId == studentId)
            || submitted < assignment.AssignedAtUtc || submitted?.Offset is { Ticks: not 0 }
            || reviewed?.Offset is { Ticks: not 0 } || (reviewed.HasValue && (!submitted.HasValue || reviewed < submitted)))
            throw new InvalidOperationException("Invalid submission snapshot.");
        Id = Guid.NewGuid();
        TeacherAccountId = assignment.TeacherAccountId;
        AssignmentId = assignment.Id;
        StudentId = studentId;
        SubmittedAtUtc = submitted;
        ReviewedAtUtc = reviewed;
    }

    public Guid Id { get; private set; }
    public Guid TeacherAccountId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
}
