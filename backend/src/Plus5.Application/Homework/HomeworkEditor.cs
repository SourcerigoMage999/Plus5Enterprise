namespace Plus5.Application.Homework;

public sealed record HomeworkReference(Guid VersionId, Guid? TaskId = null);
public sealed record HomeworkDraft(string Title, string? Goal = null, string? Instructions = null,
    Guid? GroupId = null, Guid? SourceLessonSessionId = null, Guid[]? Recipients = null,
    HomeworkReference[]? Items = null, DateTimeOffset? Due = null);

public sealed record HomeworkCommand(string Action, Guid OperationId, int ExpectedRevision,
    Guid? AssignmentId = null, HomeworkDraft? Draft = null, string? ConfirmationToken = null,
    DateTimeOffset? Due = null, string? Reason = null);

public sealed record HomeworkChoice(Guid Id, string Label);
public sealed record HomeworkScope(Guid? GroupId = null, Guid? SourceLessonSessionId = null,
    Guid[]? Students = null, string? Kind = null, string? Search = null, Guid? VersionId = null,
    HomeworkReference[]? Items = null);
public sealed record HomeworkVersion(Guid VersionId, Guid? TaskId, string Label, string? Prompt,
    string? TaskType, string[] Components);
public sealed record HomeworkSource(string? Suggestion, bool Voided, long Revision);
public sealed record HomeworkHistory(DateTimeOffset At, DateTimeOffset? Previous, DateTimeOffset? Due,
    string Reason, int Revision);
public sealed record HomeworkForm(Guid Id, int Revision, string Status, HomeworkDraft Draft,
    IReadOnlyList<HomeworkChoice> Students, string? Group, HomeworkSource? Source,
    IReadOnlyList<HomeworkHistory> Changes, DateTimeOffset? Assigned);
public sealed record HomeworkPreview(int Revision, HomeworkDraft Draft, IReadOnlyList<HomeworkChoice> Students,
    IReadOnlyList<HomeworkVersion> Content, string? Group, string ConfirmationToken);
public sealed record HomeworkReceipt(Guid Id, int Revision, string Action);
public sealed record HomeworkLookup(IReadOnlyList<HomeworkChoice> Choices, IReadOnlyList<HomeworkVersion> Content,
    HomeworkSource? Source, bool HasMore);

public enum HomeworkIssue { None, Invalid, Missing, Changed, Unavailable, Empty, BadTime, Confirmation, OperationMismatch }
public sealed record HomeworkResponse<T>(HomeworkIssue Issue, T? Value = default);

public interface IHomeworkEditor
{
    Task<HomeworkResponse<HomeworkForm>> GetAsync(Guid teacher, Guid id, CancellationToken token);
    Task<HomeworkResponse<HomeworkLookup>> OptionsAsync(Guid teacher, HomeworkScope scope, CancellationToken token);
    Task<HomeworkResponse<HomeworkPreview>> PreviewAsync(Guid teacher, HomeworkCommand command, CancellationToken token);
    Task<HomeworkResponse<HomeworkReceipt>> ExecuteAsync(Guid teacher, HomeworkCommand command, CancellationToken token);
}
