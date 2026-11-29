using System.Text.Json.Serialization;

namespace Plus5.Application.LessonSessions;

public interface IStudentDiagnosticQuery
{
    Task<StudentDiagnosticResult> ReadAsync(Guid teacherId, Guid sessionId, Guid participantId,
        Guid? activityId, int pageSize, StudentDiagnosticCursor? cursor, CancellationToken cancellationToken);
}

public enum StudentDiagnosticFailure { None, NotFound, InvalidCursor, Busy }

public sealed record StudentDiagnosticResult(
    StudentDiagnosticFailure Failure,
    StudentDiagnosticPage? Page = null,
    StudentDiagnosticCursor? Next = null);

public sealed record StudentDiagnosticCursor(long Revision, DateTimeOffset SubmittedAtUtc, Guid AttemptId);

public sealed record StudentDiagnosticPage(
    Guid SessionId, string SessionStatus, long Revision, DateTimeOffset ReadAtUtc,
    Guid ParticipantId, string ParticipantName, Guid? ActivityId, Guid? CurrentActivityId,
    Guid? PreviousParticipantId, Guid? NextParticipantId, int ParticipantPosition, int ParticipantCount,
    IReadOnlyList<StudentDiagnosticActivity> Activities);

public sealed record StudentDiagnosticActivity(Guid Id, string Name, string Status,
    bool FeedbackVisible, int SubmissionCount, IReadOnlyList<StudentDiagnosticSegment> Segments);

public sealed record StudentDiagnosticSegment(Guid Id, Guid MaterialVersionId, string Title,
    int Version, DateTimeOffset StartedAtUtc, DateTimeOffset? EndedAtUtc, int EligibleTasks,
    int SubmittedTasks, int SubmissionCount,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? CorrectTasks,
    IReadOnlyList<StudentDiagnosticTask> Tasks);

public sealed record StudentDiagnosticTask(Guid Id, int Version, string Prompt,
    IReadOnlyList<string> KnowledgeComponents,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? PossibleDifficulty,
    IReadOnlyList<StudentDiagnosticAttempt> Attempts);

public sealed record StudentDiagnosticAnswer(string Option, string? Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsCorrect,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? EarnedPoints,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? MaxPoints);

public sealed record StudentDiagnosticAttempt(Guid Id, int Number, DateTimeOffset SubmittedAtUtc,
    StudentDiagnosticAnswer Original, StudentDiagnosticAnswer Effective,
    IReadOnlyList<StudentDiagnosticCorrection> Corrections);

public sealed record StudentDiagnosticCorrection(Guid Id, Guid ActorId, DateTimeOffset CorrectedAtUtc,
    string Reason, StudentDiagnosticAnswer Previous, StudentDiagnosticAnswer Revised);
