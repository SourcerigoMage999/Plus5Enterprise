using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Plus5.Domain.Evidence;
using Plus5.Domain.LessonSessions;

namespace Plus5.Infrastructure.Persistence;

internal sealed class LessonClosureConfiguration : IEntityTypeConfiguration<LessonClosure>
{
    public void Configure(EntityTypeBuilder<LessonClosure> builder)
    {
        builder.ToTable("LessonClosures", table =>
        {
            table.HasTrigger("TR_LessonClosures_Immutable");
            table.HasCheckConstraint("CK_LessonClosures_GoalOutcome", "[GoalOutcome] BETWEEN 1 AND 4");
        });
        builder.HasKey(item => item.LessonSessionId);
        builder.Property(item => item.GoalOutcome).HasConversion<int>();
        builder.Property(item => item.ClosureSummary).HasMaxLength(LessonClosure.SummaryLimit);
        builder.Property(item => item.ObservedDifficulties).HasMaxLength(LessonClosure.NoteLimit);
        builder.Property(item => item.FollowUpText).HasMaxLength(LessonClosure.NoteLimit);
        builder.Property(item => item.HomeworkSuggestionText).HasMaxLength(LessonClosure.NoteLimit);
        builder.HasOne<LessonSession>().WithOne().HasForeignKey<LessonClosure>(item => item.LessonSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LessonClosureDispositionConfiguration : IEntityTypeConfiguration<LessonClosureDisposition>
{
    public void Configure(EntityTypeBuilder<LessonClosureDisposition> builder)
    {
        builder.ToTable("LessonClosureDispositions", table =>
        {
            table.HasTrigger("TR_LessonClosureDispositions_Immutable");
            table.HasCheckConstraint("CK_LessonClosureDispositions_Exclusion", "[EvidenceRootId] IS NULL OR [ExclusionReason] IS NULL");
        });
        builder.HasKey(item => new { item.LessonSessionId, item.AttemptId });
        builder.Property(item => item.ExclusionReason).HasMaxLength(LessonClosureDisposition.ExclusionReasonLimit);
        builder.HasOne<LessonClosure>().WithMany().HasForeignKey(item => item.LessonSessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentAttempt>().WithMany().HasForeignKey(item => item.AttemptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EvidenceEvent>().WithMany().HasForeignKey(item => item.EvidenceRootId).OnDelete(DeleteBehavior.Restrict);
    }
}
