using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Domain.Students;

namespace Plus5.Infrastructure.Persistence;

internal sealed class LessonSessionParticipantConfiguration
    : IEntityTypeConfiguration<LessonSessionParticipant>
{
    public void Configure(EntityTypeBuilder<LessonSessionParticipant> builder)
    {
        builder.ToTable("LessonSessionParticipants", table =>
            table.HasTrigger("TR_LessonSessionParticipants_Immutable"));
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.LessonSessionId, item.Id, item.StudentId });
        builder.Property(item => item.CapturedAtUtc).HasPrecision(7).IsRequired();
        builder.HasOne<LessonSession>().WithMany()
            .HasForeignKey(item => new { item.TeacherAccountId, item.LessonSessionId })
            .HasPrincipalKey(item => new { item.TeacherAccountId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany()
            .HasForeignKey(item => new { item.TeacherAccountId, item.StudentId })
            .HasPrincipalKey(item => new { item.TeacherAccountId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.LessonSessionId, item.StudentId }).IsUnique()
            .HasDatabaseName("UX_LessonSessionParticipants_Session_Student");
    }
}

internal sealed class LessonSessionActivityMaterialUsageConfiguration
    : IEntityTypeConfiguration<LessonSessionActivityMaterialUsage>
{
    public void Configure(EntityTypeBuilder<LessonSessionActivityMaterialUsage> builder)
    {
        builder.ToTable("LessonSessionActivityMaterialUsages", table =>
        {
            table.HasCheckConstraint("CK_LessonSessionActivityMaterialUsages_Time",
                "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
            table.HasTrigger("TR_LessonSessionActivityMaterialUsages_ProtectHistory");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new
        {
            item.LessonSessionActivityId,
            item.MaterialVersionId,
            item.Id,
        });
        builder.Property(item => item.StartedAtUtc).HasPrecision(7).IsRequired();
        builder.Property(item => item.EndedAtUtc).HasPrecision(7);
        builder.HasOne<LessonSessionActivity>().WithMany()
            .HasForeignKey(item => new { item.LessonSessionId, item.LessonSessionActivityId })
            .HasPrincipalKey(item => new { item.LessonSessionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MaterialVersion>().WithMany()
            .HasForeignKey(item => item.MaterialVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => item.LessonSessionActivityId).IsUnique()
            .HasFilter("[EndedAtUtc] IS NULL")
            .HasDatabaseName("UX_LessonSessionActivityMaterialUsages_Open");
        builder.HasIndex(item => new { item.LessonSessionActivityId, item.StartedAtUtc, item.Id });
    }
}

internal sealed class StudentAttemptConfiguration : IEntityTypeConfiguration<StudentAttempt>
{
    public void Configure(EntityTypeBuilder<StudentAttempt> builder)
    {
        builder.ToTable("StudentAttempts", table =>
        {
            table.HasCheckConstraint("CK_StudentAttempts_Number", "[AttemptNumber] BETWEEN 1 AND 3");
            table.HasCheckConstraint("CK_StudentAttempts_Option", "LEN([SelectedOptionKey]) = 1 AND [SelectedOptionKey] LIKE '[A-H]'");
            table.HasCheckConstraint("CK_StudentAttempts_Points", "[MaxPoints] > 0 AND [EarnedPoints] >= 0 AND [EarnedPoints] <= [MaxPoints]");
            table.HasCheckConstraint("CK_StudentAttempts_ResponseTime", "([ResponseTimeMilliseconds] IS NULL AND [ResponseTimeSource] IS NULL) OR ([ResponseTimeMilliseconds] > 0 AND [ResponseTimeSource] IS NOT NULL)");
            table.HasTrigger("TR_StudentAttempts_ProtectIntegrity");
        });
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.LessonSessionId, item.Id });
        builder.Property(item => item.SelectedOptionKey).HasMaxLength(StudentAttempt.SelectedOptionKeyMaxLength).IsFixedLength().IsRequired();
        builder.Property(item => item.EarnedPoints).HasPrecision(18, 4).IsRequired();
        builder.Property(item => item.MaxPoints).HasPrecision(18, 4).IsRequired();
        builder.Property(item => item.ResponseTimeSource).HasMaxLength(StudentAttempt.ResponseTimeSourceMaxLength);
        builder.Property(item => item.SubmittedAtUtc).HasPrecision(7).IsRequired();
        builder.Property(item => item.RequestHash).HasMaxLength(StudentAttempt.RequestHashMaxLength).IsFixedLength().IsRequired();
        builder.HasOne<LessonSessionActivity>().WithMany()
            .HasForeignKey(item => new { item.LessonSessionId, item.LessonSessionActivityId })
            .HasPrincipalKey(item => new { item.LessonSessionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LessonSessionParticipant>().WithMany()
            .HasForeignKey(item => new
            {
                item.LessonSessionId,
                item.LessonSessionParticipantId,
                item.StudentId,
            })
            .HasPrincipalKey(item => new { item.LessonSessionId, item.Id, item.StudentId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LessonSessionActivityMaterialUsage>().WithMany()
            .HasForeignKey(item => new
            {
                item.LessonSessionActivityId,
                item.MaterialVersionId,
                item.MaterialUsageId,
            })
            .HasPrincipalKey(item => new
            {
                item.LessonSessionActivityId,
                item.MaterialVersionId,
                item.Id,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LessonSessionActivityAssessableTaskVersion>().WithMany()
            .HasForeignKey(item => new
            {
                item.LessonSessionActivityId,
                item.MaterialVersionId,
                item.AssessableTaskVersionId,
            })
            .HasPrincipalKey(item => new
            {
                item.LessonSessionActivityId,
                item.MaterialVersionId,
                item.AssessableTaskVersionId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new
        {
            item.LessonSessionActivityId,
            item.StudentId,
            item.AssessableTaskVersionId,
            item.AttemptNumber,
        }).IsUnique().HasDatabaseName("UX_StudentAttempts_Activity_Student_Task_Number");
        builder.HasIndex(item => new { item.LessonSessionId, item.OperationId }).IsUnique()
            .HasDatabaseName("UX_StudentAttempts_Session_Operation");
    }
}

internal sealed class StudentAttemptCorrectionConfiguration
    : IEntityTypeConfiguration<StudentAttemptCorrection>
{
    public void Configure(EntityTypeBuilder<StudentAttemptCorrection> builder)
    {
        builder.ToTable("StudentAttemptCorrections", table =>
        {
            table.HasCheckConstraint("CK_StudentAttemptCorrections_Option", "LEN([SelectedOptionKey]) = 1 AND [SelectedOptionKey] LIKE '[A-H]'");
            table.HasCheckConstraint("CK_StudentAttemptCorrections_Points", "[EarnedPoints] BETWEEN 0 AND 1");
            table.HasTrigger("TR_StudentAttemptCorrections_AppendOnly");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.SelectedOptionKey).HasMaxLength(1).IsFixedLength().IsRequired();
        builder.Property(item => item.EarnedPoints).HasPrecision(18, 4).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(StudentAttemptCorrection.ReasonMaxLength).IsRequired();
        builder.Property(item => item.CorrectedAtUtc).HasPrecision(7).IsRequired();
        builder.HasOne<StudentAttempt>().WithMany()
            .HasForeignKey(item => new { item.LessonSessionId, item.StudentAttemptId })
            .HasPrincipalKey(item => new { item.LessonSessionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.TeacherAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.LessonSessionId, item.OperationId }).IsUnique();
        builder.HasIndex(item => new { item.StudentAttemptId, item.CorrectedAtUtc, item.Id });
    }
}

internal sealed class LessonSessionActivityAuditEventConfiguration
    : IEntityTypeConfiguration<LessonSessionActivityAuditEvent>
{
    public void Configure(EntityTypeBuilder<LessonSessionActivityAuditEvent> builder)
    {
        builder.ToTable("LessonSessionActivityAuditEvents", table =>
            table.HasTrigger("TR_LessonSessionActivityAuditEvents_AppendOnly"));
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Action).HasMaxLength(LessonSessionActivityAuditEvent.ActionMaxLength).IsRequired();
        builder.Property(item => item.OldStatus).HasConversion<int?>();
        builder.Property(item => item.NewStatus).HasConversion<int>().IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(LessonSessionActivityAuditEvent.ReasonMaxLength);
        builder.Property(item => item.OccurredAtUtc).HasPrecision(7).IsRequired();
        builder.HasOne<LessonSessionActivity>().WithMany()
            .HasForeignKey(item => new { item.LessonSessionId, item.LessonSessionActivityId })
            .HasPrincipalKey(item => new { item.LessonSessionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.TeacherAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.LessonSessionActivityId, item.OccurredAtUtc, item.Id });
    }
}
