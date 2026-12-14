using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Plus5.Domain.Evidence;
using Plus5.Domain.Groups;
using Plus5.Domain.Identity;
using Plus5.Domain.LessonPlanning;
using Plus5.Domain.LessonSessions;
using Plus5.Domain.Materials;
using Plus5.Domain.Readiness;
using Plus5.Domain.Scheduling;
using Plus5.Domain.Students;
using Plus5.Domain.Teaching;

namespace Plus5.Infrastructure.Persistence;

public sealed class Plus5DbContext(DbContextOptions<Plus5DbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<AuthenticatedSession> AuthenticatedSessions => Set<AuthenticatedSession>();

    public DbSet<AccountToken> AccountTokens => Set<AccountToken>();

    public DbSet<Program> Programs => Set<Program>();

    public DbSet<SchoolGrade> SchoolGrades => Set<SchoolGrade>();

    public DbSet<ProficiencyLevel> ProficiencyLevels => Set<ProficiencyLevel>();

    public DbSet<Curriculum> Curricula => Set<Curriculum>();

    public DbSet<CurriculumOutcome> CurriculumOutcomes => Set<CurriculumOutcome>();

    public DbSet<KnowledgeModel> KnowledgeModels => Set<KnowledgeModel>();

    public DbSet<KnowledgeArea> KnowledgeAreas => Set<KnowledgeArea>();

    public DbSet<KnowledgeComponent> KnowledgeComponents => Set<KnowledgeComponent>();

    public DbSet<CurriculumOutcomeKnowledgeComponent> CurriculumOutcomeKnowledgeComponents =>
        Set<CurriculumOutcomeKnowledgeComponent>();

    public DbSet<EvidenceEvent> EvidenceEvents => Set<EvidenceEvent>();

    public DbSet<EvidenceEventKnowledgeComponent> EvidenceEventKnowledgeComponents =>
        Set<EvidenceEventKnowledgeComponent>();

    public DbSet<Material> Materials => Set<Material>();

    public DbSet<MaterialVersion> MaterialVersions => Set<MaterialVersion>();

    public DbSet<MaterialFile> MaterialFiles => Set<MaterialFile>();

    public DbSet<MaterialShare> MaterialShares => Set<MaterialShare>();

    public DbSet<MaterialVersionCurriculumOutcome> MaterialVersionCurriculumOutcomes =>
        Set<MaterialVersionCurriculumOutcome>();

    public DbSet<MaterialVersionKnowledgeComponent> MaterialVersionKnowledgeComponents =>
        Set<MaterialVersionKnowledgeComponent>();

    public DbSet<MaterialVersionTag> MaterialVersionTags => Set<MaterialVersionTag>();

    public DbSet<AssessableTask> AssessableTasks => Set<AssessableTask>();

    public DbSet<AssessableTaskVersion> AssessableTaskVersions => Set<AssessableTaskVersion>();

    public DbSet<AssessableTaskVersionKnowledgeComponent>
        AssessableTaskVersionKnowledgeComponents =>
            Set<AssessableTaskVersionKnowledgeComponent>();

    public DbSet<PresentationDocument> PresentationDocuments => Set<PresentationDocument>();

    public DbSet<PresentationSlide> PresentationSlides => Set<PresentationSlide>();

    public DbSet<PresentationElement> PresentationElements => Set<PresentationElement>();

    public DbSet<PresentationAsset> PresentationAssets => Set<PresentationAsset>();

    public DbSet<PresentationAiSuggestion> PresentationAiSuggestions =>
        Set<PresentationAiSuggestion>();

    public DbSet<LessonPlan> LessonPlans => Set<LessonPlan>();

    public DbSet<LessonPlanVersion> LessonPlanVersions => Set<LessonPlanVersion>();

    public DbSet<LessonPlanVersionKnowledgeComponent> LessonPlanVersionKnowledgeComponents =>
        Set<LessonPlanVersionKnowledgeComponent>();

    public DbSet<KnowledgeBlock> KnowledgeBlocks => Set<KnowledgeBlock>();

    public DbSet<KnowledgeBlockVersion> KnowledgeBlockVersions => Set<KnowledgeBlockVersion>();

    public DbSet<LessonActivity> LessonActivities => Set<LessonActivity>();

    public DbSet<LessonActivityKnowledgeComponent> LessonActivityKnowledgeComponents =>
        Set<LessonActivityKnowledgeComponent>();

    public DbSet<LessonActivityMaterialVersion> LessonActivityMaterialVersions =>
        Set<LessonActivityMaterialVersion>();

    public DbSet<LessonActivityAiSuggestion> LessonActivityAiSuggestions =>
        Set<LessonActivityAiSuggestion>();

    public DbSet<LessonSession> LessonSessions => Set<LessonSession>();

    public DbSet<LessonClosure> LessonClosures => Set<LessonClosure>();

    public DbSet<LessonClosureDisposition> LessonClosureDispositions => Set<LessonClosureDisposition>();

    public DbSet<LessonSessionActivity> LessonSessionActivities => Set<LessonSessionActivity>();

    public DbSet<LessonSessionActivityMaterialVersion> LessonSessionActivityMaterialVersions =>
        Set<LessonSessionActivityMaterialVersion>();

    public DbSet<LessonSessionActivityAssessableTaskVersion> LessonSessionActivityAssessableTaskVersions =>
        Set<LessonSessionActivityAssessableTaskVersion>();

    public DbSet<LessonSessionOperation> LessonSessionOperations => Set<LessonSessionOperation>();

    public DbSet<LessonSessionAuditEvent> LessonSessionAuditEvents => Set<LessonSessionAuditEvent>();

    public DbSet<LessonSessionParticipant> LessonSessionParticipants => Set<LessonSessionParticipant>();

    public DbSet<LessonSessionActivityMaterialUsage> LessonSessionActivityMaterialUsages =>
        Set<LessonSessionActivityMaterialUsage>();

    public DbSet<StudentAttempt> StudentAttempts => Set<StudentAttempt>();

    public DbSet<StudentAttemptCorrection> StudentAttemptCorrections => Set<StudentAttemptCorrection>();

    public DbSet<LessonSessionActivityAuditEvent> LessonSessionActivityAuditEvents =>
        Set<LessonSessionActivityAuditEvent>();

    public DbSet<MasteryEstimate> MasteryEstimates => Set<MasteryEstimate>();

    public DbSet<KnowledgeAreaReadinessEstimate> KnowledgeAreaReadinessEstimates =>
        Set<KnowledgeAreaReadinessEstimate>();

    public DbSet<CurriculumOutcomeReadinessEstimate> CurriculumOutcomeReadinessEstimates =>
        Set<CurriculumOutcomeReadinessEstimate>();

    public DbSet<Student> Students => Set<Student>();

    public DbSet<Guardian> Guardians => Set<Guardian>();

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();

    public DbSet<Location> Locations => Set<Location>();

    public DbSet<RecurringSessionSeries> RecurringSessionSeries => Set<RecurringSessionSeries>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<ScheduleMaterializationIssue> ScheduleMaterializationIssues =>
        Set<ScheduleMaterializationIssue>();

    internal DbSet<ScheduleMaterializationLease> ScheduleMaterializationLeases =>
        Set<ScheduleMaterializationLease>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(Plus5DbContext).Assembly);
    }
}
