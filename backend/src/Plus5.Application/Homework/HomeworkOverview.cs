namespace Plus5.Application.Homework;

public sealed record HomeworkFilter(string? Search = null, Guid? StudentId = null, Guid? GroupId = null,
    string? Tab = null, string? Due = null, DateOnly? From = null, DateOnly? Through = null,
    string? Source = null, string? Sort = null, int? PageSize = null, string? Cursor = null);

public sealed record HomeworkRow(Guid Id, string Title, string Status, string Context, bool Linked, bool Voided,
    DateTimeOffset? Assigned, DateTimeOffset? Due, int Total, int Submitted, int Waiting, int Late, bool Overdue);

public sealed record HomeworkOverview(IReadOnlyList<HomeworkRow> Rows, int Assignments, int Submitted, int Waiting,
    int Missing, int Overdue, int Upcoming, string? NextCursor);

public sealed record HomeworkOption
{
    public Guid Id { get; init; }
    public required string Label { get; init; }
}
public enum HomeworkFailure { None, Invalid, Missing }
public sealed record HomeworkResult<T>(HomeworkFailure Failure, T? Data = default);

public interface IHomeworkOverviewQuery
{
    Task<HomeworkResult<HomeworkOverview>> ReadAsync(Guid teacherId, HomeworkFilter filter, CancellationToken token);
    Task<HomeworkResult<IReadOnlyList<HomeworkOption>>> OptionsAsync(Guid teacherId, string kind, string? search,
        Guid? selectedId, CancellationToken token);
}
