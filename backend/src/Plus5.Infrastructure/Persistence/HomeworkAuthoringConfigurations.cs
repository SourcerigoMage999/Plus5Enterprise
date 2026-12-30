using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Plus5.Domain.Homework;
using Plus5.Domain.Materials;

namespace Plus5.Infrastructure.Persistence;

internal sealed class HomeworkItemConfiguration : IEntityTypeConfiguration<HomeworkContentItem>
{
    public void Configure(EntityTypeBuilder<HomeworkContentItem> builder)
    {
        builder.ToTable("HomeworkContentItems", table =>
        {
            table.HasTrigger("TR_HomeworkContentItems_Freeze");
            table.HasCheckConstraint("CK_HomeworkContentItems_Position", "[Position] BETWEEN 0 AND 19");
        });
        builder.HasKey(r => new { r.TeacherAccountId, r.AssignmentId, r.Position });
        builder.HasOne<HomeworkAssignment>().WithMany(a => a.Items)
            .HasForeignKey(r => new { r.TeacherAccountId, r.AssignmentId })
            .HasPrincipalKey(a => new { a.TeacherAccountId, a.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaterialVersion>().WithMany().HasForeignKey(r => r.MaterialVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AssessableTaskVersion>().WithMany()
            .HasForeignKey(r => new { r.MaterialVersionId, r.AssessableTaskVersionId })
            .HasPrincipalKey(v => new { v.MaterialVersionId, v.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HomeworkDeadlineConfiguration : IEntityTypeConfiguration<HomeworkDeadlineChange>
{
    public void Configure(EntityTypeBuilder<HomeworkDeadlineChange> builder)
    {
        builder.ToTable("HomeworkDeadlineChanges", table =>
        {
            table.HasTrigger("TR_HomeworkDeadlineChanges_Immutable");
            table.HasCheckConstraint("CK_HomeworkDeadlineChanges_Reason", "LEN(TRIM([Reason])) > 0 AND [Revision] > 1");
        });
        builder.HasKey(r => new { r.TeacherAccountId, r.AssignmentId, r.Revision });
        builder.Property(r => r.Reason).HasMaxLength(1000);
        builder.HasOne<HomeworkAssignment>().WithMany().HasForeignKey(r => new { r.TeacherAccountId, r.AssignmentId })
            .HasPrincipalKey(a => new { a.TeacherAccountId, a.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HomeworkOperationConfiguration : IEntityTypeConfiguration<HomeworkOperation>
{
    public void Configure(EntityTypeBuilder<HomeworkOperation> builder)
    {
        builder.ToTable("HomeworkOperations", t => t.HasTrigger("TR_HomeworkOperations_Protect"));
        builder.HasKey(r => new { r.TeacherAccountId, r.OperationId });
        builder.HasIndex(r => r.RecordedAtUtc);
        builder.Property(r => r.Command).HasMaxLength(24);
        builder.Property(r => r.Fingerprint).HasMaxLength(64).IsUnicode(false);
        builder.HasOne<HomeworkAssignment>().WithMany().HasForeignKey(r => new { r.TeacherAccountId, r.AssignmentId })
            .HasPrincipalKey(a => new { a.TeacherAccountId, a.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HomeworkAssignment>().WithMany().HasForeignKey(r => new { r.TeacherAccountId, r.OriginalId })
            .HasPrincipalKey(a => new { a.TeacherAccountId, a.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
