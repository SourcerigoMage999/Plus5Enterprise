using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Plus5.Application.Identity;
using Plus5.Application.Students;
using Plus5.Application.Groups;
using Plus5.Infrastructure.Groups;
using Plus5.Domain.Identity;
using Plus5.Infrastructure.Identity;
using Plus5.Infrastructure.Students;
using Plus5.Application.Scheduling;
using Plus5.Application.Evidence;
using Plus5.Application.Readiness;
using Plus5.Infrastructure.Evidence;
using Plus5.Infrastructure.Readiness;
using Plus5.Infrastructure.Scheduling;
using Plus5.Application.Materials;
using Plus5.Infrastructure.Materials;
using Plus5.Application.Dashboard;
using Plus5.Infrastructure.Dashboard;
using Plus5.Application.LessonPlanning;
using Plus5.Infrastructure.LessonPlanning;
using Plus5.Application.LessonSessions;
using Plus5.Infrastructure.LessonSessions;

namespace Plus5.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    private const int CommandTimeoutSeconds = 30;

    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        string? connectionString,
        bool allowUntrustedServerCertificate,
        string? dataProtectionCertificatePath,
        string? dataProtectionCertificatePassword,
        bool allowUnprotectedDataProtectionKeys)
    {
        ArgumentNullException.ThrowIfNull(services);

        ValidateConnectionString(connectionString, allowUntrustedServerCertificate);

        services.AddDbContext<Plus5DbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlServerOptions =>
                {
                    sqlServerOptions.CommandTimeout(CommandTimeoutSeconds);
                    sqlServerOptions.MigrationsAssembly(typeof(Plus5DbContext).Assembly.FullName);
                }));

        services.AddScoped<ILessonSessionService, EfLessonSessionService>();
        services.AddScoped<IStudentDiagnosticQuery, EfStudentDiagnosticQuery>();
        services.AddScoped<ILiveLessonSummaryQuery, EfLiveLessonSummaryQuery>();
        services.AddScoped<Plus5.Application.Homework.IHomeworkOverviewQuery, Plus5.Infrastructure.Homework.EfHomeworkOverviewQuery>();
        services.AddScoped<Plus5.Application.Homework.IHomeworkEditor, Plus5.Infrastructure.Homework.EfHomeworkEditor>();
        services.AddScoped<ILessonHistoryQuery, EfLessonHistoryQuery>();
        services.AddScoped<ILessonHistoryDetailQuery, EfLessonHistoryQuery>();
        services.AddScoped<ILessonClosureService, EfLessonClosureService>();
        services.AddScoped<IActivityRuntimeService, EfActivityRuntimeService>();

        var dataProtection = services.AddDataProtection()
            .SetApplicationName("Plus5Enterprise")
            .PersistKeysToDbContext<Plus5DbContext>();

        var hasCertificatePath = !string.IsNullOrWhiteSpace(dataProtectionCertificatePath);
        var hasCertificatePassword = !string.IsNullOrWhiteSpace(dataProtectionCertificatePassword);

        if (hasCertificatePath != hasCertificatePassword)
        {
            throw new InvalidOperationException(
                "Data Protection certificate path and password must be supplied together.");
        }

        if (hasCertificatePath && hasCertificatePassword)
        {
            if (!Path.IsPathFullyQualified(dataProtectionCertificatePath!))
            {
                throw new InvalidOperationException(
                    "The Data Protection certificate path must be absolute.");
            }

            X509Certificate2 certificate;

            try
            {
                certificate = X509CertificateLoader.LoadPkcs12FromFile(
                    dataProtectionCertificatePath!,
                    dataProtectionCertificatePassword,
                    X509KeyStorageFlags.EphemeralKeySet);
            }
            catch (Exception exception) when (exception is CryptographicException
                or IOException
                or UnauthorizedAccessException)
            {
                throw new InvalidOperationException(
                    "The Data Protection certificate could not be loaded.");
            }

            dataProtection.ProtectKeysWithCertificate(certificate);
        }
        else if (!allowUnprotectedDataProtectionKeys)
        {
            throw new InvalidOperationException(
                "A Data Protection certificate is required outside Development.");
        }

        services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<ITeacherAuthenticationService, TeacherAuthenticationService>();
        services.AddScoped<IStudentListQuery, EfStudentListQuery>();
        services.AddScoped<IGroupQuery, EfGroupQuery>();
        services.AddScoped<IGroupCreationQuery, EfGroupCreationQuery>();
        services.AddScoped<IGroupCreationService, EfGroupCreationService>();
        services.AddScoped<IGroupEditingQuery, EfGroupEditingQuery>();
        services.AddScoped<IGroupEditingService, EfGroupEditingService>();
        services.AddScoped<IGroupMembershipService, EfGroupMembershipService>();
        services.AddScoped<IScheduleCalendarQuery, EfScheduleCalendarQuery>();
        services.AddScoped<IScheduleSessionDetailQuery, EfScheduleSessionDetailQuery>();
        services.AddScoped<IScheduleCreationService, EfScheduleCreationService>();
        services.AddScoped<IScheduleEditingQuery, EfScheduleEditingQuery>();
        services.AddScoped<IScheduleEditingService, EfScheduleEditingService>();
        services.AddScoped<IScheduleMaterializationService, EfScheduleMaterializationService>();
        services.AddScoped<IStudentCreationService, EfStudentCreationService>();
        services.AddScoped<IStudentDossierQuery, EfStudentDossierQuery>();
        services.AddScoped<IStudentEditingService, EfStudentEditingService>();
        services.AddScoped<EfEvidenceEmissionService>();
        services.AddScoped<IEvidenceEmissionService>(provider => provider.GetRequiredService<EfEvidenceEmissionService>());
        services.AddScoped<IMasteryReadinessProjectionService, EfMasteryReadinessProjectionService>();
        services.AddScoped<IStudentReadinessQuery, EfStudentReadinessQuery>();
        services.AddScoped<IStudentKnowledgeDetailQuery, EfStudentKnowledgeDetailQuery>();
        services.AddScoped<IMaterialLibraryQuery, EfMaterialLibraryQuery>();
        services.AddScoped<IMaterialDetailQuery, EfMaterialDetailQuery>();
        services.AddScoped<IMaterialImportQuery, EfMaterialImportQuery>();
        services.AddScoped<IMaterialImportService, EfMaterialImportService>();
        services.AddScoped<IMaterialEditingQuery, EfMaterialEditingQuery>();
        services.AddScoped<IMaterialEditingService, EfMaterialEditingService>();
        services.AddScoped<IMaterialSharingQuery, EfMaterialSharingQuery>();
        services.AddScoped<IMaterialSharingService, EfMaterialSharingService>();
        services.AddScoped<IPresentationEditorQuery, EfPresentationEditorQuery>();
        services.AddScoped<IPresentationSlideService, EfPresentationSlideService>();
        services.AddScoped<IPresentationElementService, EfPresentationElementService>();
        services.AddScoped<IPresentationPublishService, EfPresentationPublishService>();
        services.AddScoped<IPresentationAiSuggestionService, EfPresentationAiSuggestionService>();
        services.AddScoped<ITeacherDashboardQuery, EfTeacherDashboardQuery>();
        services.AddScoped<ILessonGoalSelectionQuery, EfLessonGoalSelectionQuery>();
        services.AddScoped<ILessonGoalSelectionService, EfLessonGoalSelectionService>();
        services.AddScoped<ILessonStructureService, EfLessonStructureService>();
        services.AddScoped<ILessonPlanEditorService, EfLessonPlanEditorService>();
        services.AddScoped<ILessonPlanConfirmationService, EfLessonPlanConfirmationService>();
        services.AddScoped<ILessonActivityEditingService, EfLessonActivityEditingService>();
        services.AddScoped<ILessonBuilderAiContextBuilder, EfLessonBuilderAiContextBuilder>();
        services.AddScoped<ILessonActivityAiSuggestionService, EfLessonActivityAiSuggestionService>();
        services.AddSingleton<IMaterialFileValidator, MaterialFileValidator>();
        services.AddSingleton<IPresentationAssetValidator, PresentationAssetValidator>();
        services.AddSingleton<IMaterialObjectStorage, S3MaterialObjectStorage>();
        services.AddSingleton<IMalwareScanner, ClamAvMalwareScanner>();
        services.AddScoped<IReadinessRefreshService, EfReadinessRefreshService>();
        services.AddScoped<IAccountEmailSender, SmtpAccountEmailSender>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    public static void ValidateConnectionString(
        string? connectionString,
        bool allowUntrustedServerCertificate)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 is required and must be supplied through the environment/secrets layer.");
        }

        SqlConnectionStringBuilder builder;

        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 is not a valid SQL Server connection string.");
        }

        if (string.IsNullOrWhiteSpace(builder.DataSource)
            || string.IsNullOrWhiteSpace(builder.InitialCatalog))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 must specify both Server and Database.");
        }

        var encryptionMode = Convert.ToString(builder["Encrypt"], CultureInfo.InvariantCulture);

        if (string.Equals(encryptionMode, "False", StringComparison.OrdinalIgnoreCase)
            || string.Equals(encryptionMode, "Optional", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 must enable transport encryption.");
        }

        if (builder.TrustServerCertificate && !allowUntrustedServerCertificate)
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 may trust an unverified server certificate only in Development.");
        }

        if (!string.IsNullOrWhiteSpace(builder.AttachDBFilename))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Plus5 may not use AttachDBFilename.");
        }
    }
}
