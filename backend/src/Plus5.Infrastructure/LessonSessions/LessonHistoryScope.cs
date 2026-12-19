using System.Security.Cryptography;
using System.Text.Json;
using Plus5.Application.LessonSessions;
using Plus5.Domain.LessonSessions;

namespace Plus5.Infrastructure.LessonSessions;

internal static class LessonHistoryScope
{
    public const string TimeZoneId = "Europe/Zagreb";
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    public static DateOnly Today(DateTimeOffset utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, Zone).DateTime);

    public static DateTimeOffset ToUtc(DateOnly day) => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), Zone);

    public static bool IsValid(LessonHistoryFilter filter) => filter.Search?.Length is not > 120
        && filter.PageSize is null or >= 1 and <= 50 && filter.Cursor?.Length is not > 320
        && !(filter.StudentId.HasValue && filter.GroupId.HasValue)
        && filter.StudentId != Guid.Empty && filter.GroupId != Guid.Empty && filter.ProgramId != Guid.Empty
        && filter.SchoolGradeId != Guid.Empty && filter.KnowledgeComponentId != Guid.Empty && filter.MaterialVersionId != Guid.Empty
        && (filter.From is null || filter.From.Value > DateOnly.MinValue)
        && (filter.Through is null || filter.Through.Value < DateOnly.MaxValue)
        && (filter.Through is null || filter.From is null || filter.From <= filter.Through)
        && filter.Status is null or nameof(LessonSessionStatus.Completed) or nameof(LessonSessionStatus.Voided)
        && filter.GoalOutcome is null or nameof(LessonGoalOutcome.Achieved) or nameof(LessonGoalOutcome.PartiallyAchieved)
            or nameof(LessonGoalOutcome.NotAchieved) or nameof(LessonGoalOutcome.InsufficientlyAssessed)
        && filter.Kind is null or "Individual" or "Group";

    public static string Fingerprint(Guid teacherId, LessonHistoryFilter filter) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { teacherId, Filter = filter with { Cursor = null } })));

    public sealed record Cursor(DateTimeOffset StartedAtUtc, Guid Id, string Fingerprint)
    {
        public string Encode() => Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(this));

        public static Cursor? Decode(string value, string fingerprint)
        {
            try
            {
                var cursor = JsonSerializer.Deserialize<Cursor>(Convert.FromBase64String(value));
                return cursor is { Id: var id, StartedAtUtc.Offset.Ticks: 0 } && id != Guid.Empty
                    && cursor.Fingerprint == fingerprint ? cursor : null;
            }
            catch (Exception exception) when (exception is JsonException or FormatException)
            {
                return null;
            }
        }
    }
}
