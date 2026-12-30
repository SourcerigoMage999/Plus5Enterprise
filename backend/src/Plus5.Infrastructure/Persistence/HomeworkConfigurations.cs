using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Plus5.Domain.Groups;
using Plus5.Domain.Homework;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Students;

namespace Plus5.Infrastructure.Persistence;

internal sealed class HomeworkConfiguration : IEntityTypeConfiguration<HomeworkAssignment>
{
    public void Configure(EntityTypeBuilder<HomeworkAssignment> builder)
    {
        builder.ToTable("HomeworkAssignments", table =>
        {
            table.HasTrigger("TR_HomeworkAssignments_Context");
            table.HasTrigger("TR_HomeworkAssignments_Content");
            table.HasCheckConstraint("CK_Homework_PlannedDue", "[Status] = 1 OR [PlannedDueAtUtc] IS NULL");
            table.HasCheckConstraint("CK_Homework_State", """
                [Revision] > 0 AND LEN(TRIM([Title])) > 0 AND [ChangedAtUtc] >= [CreatedAtUtc] AND
                (([Status] IN (1,4) AND [AssignedAtUtc] IS NULL AND [DueAtUtc] IS NULL) OR
                 ([Status] IN (2,3,4) AND [AssignedAtUtc] IS NOT NULL AND [AssignedAtUtc] >= [CreatedAtUtc]
                 AND [ChangedAtUtc] >= [AssignedAtUtc] AND ([DueAtUtc] IS NULL OR [DueAtUtc] > [AssignedAtUtc])))
                """);
        });
        builder.HasKey(a => a.Id);
        builder.HasAlternateKey(a => new { a.TeacherAccountId, a.Id });
        builder.Property(a => a.Title).HasMaxLength(200);
        builder.Property(a => a.Revision).IsConcurrencyToken();
        builder.Property(a => a.Goal).HasMaxLength(1000);
        builder.HasIndex(a => new { a.TeacherAccountId, a.AssignedAtUtc, a.Id });
        builder.HasIndex(a => new { a.TeacherAccountId, a.Status, a.DueAtUtc, a.Id });
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(a => a.TeacherAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Group>().WithMany().HasForeignKey(a => new { a.TeacherAccountId, a.GroupId })
            .HasPrincipalKey(g => new { g.TeacherAccountId, g.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LessonSession>().WithMany().HasForeignKey(a => new { a.TeacherAccountId, a.SourceLessonSessionId })
            .HasPrincipalKey(s => new { s.TeacherAccountId, s.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecipientConfiguration : IEntityTypeConfiguration<HomeworkAssignmentRecipient>
{
    public void Configure(EntityTypeBuilder<HomeworkAssignmentRecipient> builder)
    {
        builder.ToTable("HomeworkAssignmentRecipients", t => t.HasTrigger("TR_HomeworkRecipients_Freeze"));
        builder.HasKey(r => new { r.TeacherAccountId, r.AssignmentId, r.StudentId });
        builder.HasOne<HomeworkAssignment>().WithMany(a => a.Recipients)
            .HasForeignKey(r => new { r.TeacherAccountId, r.AssignmentId })
            .HasPrincipalKey(a => new { a.TeacherAccountId, a.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(r => new { r.TeacherAccountId, r.StudentId })
            .HasPrincipalKey(s => new { s.TeacherAccountId, s.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SubmissionConfiguration : IEntityTypeConfiguration<HomeworkSubmission>
{
    public void Configure(EntityTypeBuilder<HomeworkSubmission> builder)
    {
        builder.ToTable("HomeworkSubmissions", table =>
        {
            table.HasTrigger("TR_HomeworkSubmissions_Time");
            table.HasCheckConstraint("CK_Homework_Review", "[ReviewedAtUtc] IS NULL OR ([SubmittedAtUtc] IS NOT NULL AND [ReviewedAtUtc] >= [SubmittedAtUtc])");
        });
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => new { s.AssignmentId, s.StudentId }).IsUnique();
        builder.HasOne<HomeworkAssignmentRecipient>().WithOne(r => r.Submission)
            .HasForeignKey<HomeworkSubmission>(s => new { s.TeacherAccountId, s.AssignmentId, s.StudentId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
