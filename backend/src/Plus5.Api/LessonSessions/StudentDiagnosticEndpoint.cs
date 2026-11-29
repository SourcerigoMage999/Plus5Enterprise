using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Plus5.Api.Identity;
using Plus5.Application.LessonSessions;

namespace Plus5.Api.LessonSessions;

internal static class StudentDiagnosticEndpoint
{
    public static async Task<IResult> ReadAsync(Guid lessonSessionId, Guid participantId,
        Guid? activityId, string? cursor, int? pageSize, HttpContext context,
        IDataProtectionProvider protection, IStudentDiagnosticQuery query, CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!IdentityClaims.TryRead(context.User, out var teacherId, out _)) return TypedResults.Unauthorized();
        if (pageSize is < 1 or > 100 || cursor is { Length: > 1024 or 0 })
            return Problem(400, "student_diagnostic_invalid_page");

        var protector = protection.CreateProtector("StudentDiagnosticCursor.v1", teacherId.ToString("N"),
            lessonSessionId.ToString("N"), participantId.ToString("N"), activityId?.ToString("N") ?? "all");
        StudentDiagnosticCursor? seek = null;
        if (cursor is not null)
        {
            try { seek = JsonSerializer.Deserialize<StudentDiagnosticCursor>(protector.Unprotect(cursor)); }
            catch (Exception exception) when (exception is CryptographicException or JsonException or FormatException)
            {
                return Problem(400, "student_diagnostic_invalid_page");
            }
            if (seek is null) return Problem(400, "student_diagnostic_invalid_page");
        }

        var result = await query.ReadAsync(teacherId, lessonSessionId, participantId, activityId, pageSize ?? 25,
            seek, cancellationToken);
        if (result.Failure == StudentDiagnosticFailure.NotFound) return Problem(404, "student_diagnostic_not_found");
        if (result.Failure == StudentDiagnosticFailure.Busy) return Problem(503, "student_diagnostic_busy");
        if (result.Failure != StudentDiagnosticFailure.None) return Problem(400, "student_diagnostic_invalid_page");

        var nextCursor = result.Next is null ? null : protector.Protect(JsonSerializer.Serialize(result.Next));
        return TypedResults.Ok(new DiagnosticResponse(result.Page!, nextCursor));
    }

    private static IResult Problem(int status, string code) => Results.Problem(
        statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });

    private sealed record DiagnosticResponse(StudentDiagnosticPage Page, string? NextCursor);
}
