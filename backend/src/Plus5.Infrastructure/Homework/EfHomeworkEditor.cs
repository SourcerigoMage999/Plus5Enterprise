using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Plus5.Application.Homework;
using Plus5.Domain.Homework;
using Plus5.Infrastructure.Persistence;
using static Plus5.Application.Homework.HomeworkIssue;

namespace Plus5.Infrastructure.Homework;

public sealed class EfHomeworkEditor(Plus5DbContext db, TimeProvider clock, IDataProtectionProvider protection)
    : IHomeworkEditor
{
    private readonly IDataProtector _confirmation = protection.CreateProtector("Plus5.Homework.Activation.v1");
    private sealed record Confirmation(string Digest, DateTimeOffset Expires);

    private IQueryable<HomeworkAssignment> Owned(Guid teacher) =>
        db.Set<HomeworkAssignment>().Where(a => a.TeacherAccountId == teacher);

    private IQueryable<HomeworkAssignment> WithDraftData(Guid teacher) =>
        Owned(teacher).Include(a => a.Recipients).Include(a => a.Items).AsSplitQuery();

    private static HomeworkDraft Project(HomeworkAssignment a) =>
        new(a.Title, a.Goal, a.Instructions, a.GroupId, a.SourceLessonSessionId,
            a.Recipients.Select(r => r.StudentId).Order().ToArray(),
            a.Items.OrderBy(r => r.Position).Select(r => new HomeworkReference(r.MaterialVersionId,
                r.AssessableTaskVersionId)).ToArray(), a.Status == HomeworkStatus.Draft ? a.PlannedDueAtUtc : a.DueAtUtc);

    public Task<HomeworkResponse<HomeworkLookup>> OptionsAsync(Guid teacher, HomeworkScope scope, CancellationToken token) =>
        new HomeworkCatalog(db, teacher, clock.GetUtcNow()).OptionsAsync(scope, token);

    public async Task<HomeworkResponse<HomeworkForm>> GetAsync(Guid teacher, Guid id, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var a = await WithDraftData(teacher).AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, token);
        if (a == null) return new(Missing);
        var draft = Project(a);
        var catalog = new HomeworkCatalog(db, teacher, clock.GetUtcNow());
        var students = await catalog.RecipientsAsync(draft.Recipients!, token);
        var group = await catalog.GroupAsync(a.GroupId, false, token);
        var source = await catalog.SourceAsync(a.SourceLessonSessionId, token);
        var changes = await db.Set<HomeworkDeadlineChange>().Where(h => h.TeacherAccountId == teacher && h.AssignmentId == id)
            .OrderByDescending(h => h.Revision).Take(100).Select(h => new HomeworkHistory(h.ChangedAtUtc, h.PreviousDueAtUtc,
                h.NewDueAtUtc, h.Reason, h.Revision)).ToArrayAsync(token);
        await tx.CommitAsync(token);
        return new(None, new(a.Id, a.Revision, a.Status.ToString(), draft, students, group, source, changes, a.AssignedAtUtc));
    }

    private static string Digest<T>(T value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private bool Confirmed(string? token, string digest, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(token)) return false;
        try
        {
            var proof = JsonSerializer.Deserialize<Confirmation>(_confirmation.Unprotect(token));
            return proof != null && proof.Expires > now && proof.Digest == digest;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or FormatException)
        {
            return false;
        }
    }

    private static HomeworkIssue Validate(HomeworkCommand c, bool preview)
    {
        if (c.OperationId == Guid.Empty || c.AssignmentId == Guid.Empty || c.ExpectedRevision < 0 ||
            c.AssignmentId.HasValue != (c.ExpectedRevision > 0) || c.ConfirmationToken?.Length > 2048)
            return Invalid;
        if (preview && c.Action != "activate") return Invalid;
        if (c.Action == "deadline")
            return c.AssignmentId.HasValue && c.Draft == null && !string.IsNullOrWhiteSpace(c.Reason)
                && c.Reason.Length <= 1000 && c.Due?.Offset is not { Ticks: not 0 } ? None : Invalid;
        if (c.Action == "duplicate") return c.AssignmentId.HasValue && c.Draft == null ? None : Invalid;
        if (c.Action is not ("draft" or "activate") || c.Draft is not { } d ||
            string.IsNullOrWhiteSpace(d.Title) || d.Title.Length > 200 || d.Goal?.Length > 1000 ||
            d.Instructions?.Length > 10000 || d.GroupId == Guid.Empty || d.SourceLessonSessionId == Guid.Empty ||
            d.Items?.Length > 20 || d.Recipients?.Length > HomeworkCatalog.StudentLimit ||
            d.Due?.Offset is { Ticks: not 0 }) return Invalid;
        var ids = d.Recipients ?? [];
        var items = d.Items ?? [];
        if (ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length || (d.GroupId == null && ids.Length > 1)
            || items.Any(i => i == null || i.VersionId == Guid.Empty || i.TaskId == Guid.Empty)
            || items.Distinct().Count() != items.Length) return Invalid;
        return c.Action == "activate" && (ids.Length == 0 || (items.Length == 0 && string.IsNullOrWhiteSpace(d.Instructions)))
            ? Empty : None;
    }

    private static HomeworkIssue CheckContext(HomeworkCommand c, HomeworkAssignment? original)
    {
        if (original == null) return c.AssignmentId.HasValue ? Missing : None;
        if (c.ExpectedRevision != original.Revision) return Changed;
        if (c.Action == "duplicate") return None;
        if (c.Action == "deadline") return original.Status == HomeworkStatus.Active ? None : Changed;
        return original.Status == HomeworkStatus.Draft && original.GroupId == c.Draft!.GroupId &&
            original.SourceLessonSessionId == c.Draft.SourceLessonSessionId ? None : Changed;
    }

    private static async Task<(HomeworkIssue Issue, IReadOnlyList<HomeworkVersion> Content)> ResolveAsync(
        HomeworkCatalog catalog, HomeworkReference[] items, CancellationToken token)
    {
        var versions = await catalog.VersionsAsync(items.Select(i => i.VersionId).Distinct().ToArray(),
            items.Where(i => i.TaskId.HasValue).Select(i => i.TaskId!.Value).ToArray(), token);
        var content = new List<HomeworkVersion>();
        foreach (var item in items)
        {
            var row = versions.Find(v => v.VersionId == item.VersionId && v.TaskId == item.TaskId);
            if (row == null) return (HomeworkIssue.Unavailable, []);
            content.Add(row);
        }
        return (None, content);
    }

    private async Task<HomeworkResponse<HomeworkPreview>> InspectAsync(Guid teacher, HomeworkCommand command,
        HomeworkDraft draft, DateTimeOffset now, bool issueToken, CancellationToken token)
    {
        var catalog = new HomeworkCatalog(db, teacher, now);
        var group = await catalog.GroupAsync(draft.GroupId, true, token);
        var source = await catalog.SourceAsync(draft.SourceLessonSessionId, token);
        if ((draft.GroupId.HasValue && group == null) || (draft.SourceLessonSessionId.HasValue && source == null))
            return new(Missing);
        if (source?.Voided == true) return new(Changed);
        var (students, members) = await catalog.SelectionAsync(draft, token);
        if (members.Length > HomeworkCatalog.StudentLimit) return new(Invalid);
        if (students.Count != (draft.Recipients?.Length ?? 0)) return new(command.ConfirmationToken == null ? Missing : Changed);
        var (issue, content) = await ResolveAsync(catalog, draft.Items ?? [], token);
        if (issue != None) return new(issue);
        var confirmation = string.Empty;
        if (command.Action == "activate")
        {
            if (draft.Due <= now) return new(BadTime);
            var fingerprint = Digest(new { teacher, command.AssignmentId, command.ExpectedRevision, command.OperationId,
                Draft = draft, students, members, group, Revision = source?.Revision, content });
            if (issueToken)
            {
                confirmation = _confirmation.Protect(JsonSerializer.Serialize(new Confirmation(fingerprint, now.AddMinutes(10))));
            }
            else if (!Confirmed(command.ConfirmationToken, fingerprint, now)) return new(HomeworkIssue.Confirmation);
        }
        return new(None, new(command.ExpectedRevision, draft, students, content, group, confirmation));
    }

    public async Task<HomeworkResponse<HomeworkPreview>> PreviewAsync(Guid teacher, HomeworkCommand command, CancellationToken token)
    {
        var issue = Validate(command, true);
        if (issue != None) return new(issue);
        var original = command.AssignmentId.HasValue ? await Owned(teacher).AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == command.AssignmentId, token) : null;
        issue = CheckContext(command, original);
        if (issue != None) return new(issue);
        return await InspectAsync(teacher, command, command.Draft!, clock.GetUtcNow(), true, token);
    }

    public async Task<HomeworkResponse<HomeworkReceipt>> ExecuteAsync(Guid teacher, HomeworkCommand command, CancellationToken token)
    {
        var issue = Validate(command, false);
        if (issue != None) return new(issue);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            // Lock before reading the receipt. Concurrent direct creates have no assignment row to lock yet.
            var resource = $"Homework:{teacher:N}:{command.OperationId:N}";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                    @LockOwner='Transaction', @LockTimeout=5000;
                IF @result < 0 THROW 52109, 'Concurrent homework operation.', 1;
                """, token);
            var result = await ApplyAsync(teacher, command, token);
            if (result.Issue == None) await tx.CommitAsync(token);
            return result;
        }
        catch (DbUpdateConcurrencyException) { return new(Changed); }
        catch (Exception ex) when ((ex.GetBaseException() as SqlException)?.Number is 1205 or 2601 or 2627 or 52109)
        {
            return new(Changed);
        }
        finally { db.ChangeTracker.Clear(); }
    }

    private async Task<HomeworkResponse<HomeworkReceipt>> ApplyAsync(Guid teacher, HomeworkCommand command, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var original = command.AssignmentId.HasValue ? await WithDraftData(teacher)
            .SingleOrDefaultAsync(a => a.Id == command.AssignmentId, token) : null;
        if (command.AssignmentId.HasValue && original == null) return new(Missing);
        var hash = Digest(command with { ConfirmationToken = null });
        var prior = await db.Set<HomeworkOperation>().AsNoTracking().SingleOrDefaultAsync(o =>
            o.TeacherAccountId == teacher && o.OperationId == command.OperationId, token);
        if (prior != null)
        {
            if (!await Owned(teacher).AnyAsync(a => a.Id == prior.AssignmentId, token)) return new(Missing);
            if (prior.Fingerprint != hash) return new(OperationMismatch);
            return new(None, new(prior.AssignmentId, prior.Revision, prior.Command));
        }
        var issue = CheckContext(command, original);
        if (issue != None) return new(issue);

        HomeworkAssignment assignment;
        if (command.Action == "deadline")
        {
            assignment = original!;
            if (command.Due == assignment.DueAtUtc || command.Due <= assignment.AssignedAtUtc) return new(BadTime);
            db.Add(assignment.ChangeDue(command.Due, command.Reason!, now));
        }
        else
        {
            var copying = command.Action == "duplicate";
            var draft = copying ? Project(original!) with
            {
                GroupId = null, SourceLessonSessionId = null, Recipients = [], Due = null
            } : command.Draft!;
            var review = await InspectAsync(teacher, command, draft, now, false, token);
            if (review.Issue != None) return new(review.Issue);
            assignment = copying || original == null
                ? new HomeworkAssignment(teacher, draft.Title, now, draft.GroupId, draft.SourceLessonSessionId)
                : original;
            if (assignment != original) db.Add(assignment);
            // Clear previous positions while Draft. The same composite key can be selected again.
            if (assignment.Items.Count > 0)
            {
                db.RemoveRange(assignment.Items);
                await db.SaveChangesAsync(token);
                assignment.Items.Clear();
            }
            var recipients = draft.Recipients ?? [];
            db.RemoveRange(assignment.Recipients.Where(r => !recipients.Contains(r.StudentId)).ToList());
            assignment.EditDraft(draft.Title, draft.Goal, draft.Instructions, draft.Due, recipients,
                (draft.Items ?? []).Select(i => (i.VersionId, i.TaskId)).ToList(), now);
            await db.SaveChangesAsync(token);
            if (command.Action == "activate")
            {
                assignment.Activate(now, draft.Due);
                await db.SaveChangesAsync(token);
                foreach (var student in recipients)
                    db.Add(new HomeworkSubmission(assignment, student, null, null));
            }
        }

        db.Add(new HomeworkOperation(assignment, command.OperationId, command.Action, hash, now, command.AssignmentId));
        await db.SaveChangesAsync(token);
        return new(None, new(assignment.Id, assignment.Revision, command.Action));
    }
}
