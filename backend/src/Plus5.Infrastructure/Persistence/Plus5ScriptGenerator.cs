using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Update;
using Plus5.Infrastructure.Persistence.Migrations;

namespace Plus5.Infrastructure.Persistence;

internal sealed class Plus5ScriptGenerator(
    MigrationsSqlGeneratorDependencies dependencies,
    ICommandBatchPreparer commandBatchPreparer)
    : SqlServerMigrationsSqlGenerator(dependencies, commandBatchPreparer)
{
    // Match exact Up SQL from the affected migrations, including successive versions of a trigger.
    private static readonly HashSet<string> HistoricalTriggers = GetHistoricalTriggers();

    private static HashSet<string> GetHistoricalTriggers()
    {
        Migration[] migrations =
        [
            new AddEvidenceEventModel(),
            new AddMaterialStorageFoundation(),
            new AddMaterialMetadataMapping(),
            new AddAssessableTaskMetadata(),
            new AddPresentationSlideDocumentModel(),
            new AddPresentationCoreElements(),
            new AddPresentationTeachingElements(),
            new AddPresentationQuickChecks(),
            new AddLessonGoalSelection(),
            new AddLessonStructureTimeline(),
            new AddLessonMaterialAttachments(),
            new AddLessonActivityDetailEditingAi(),
            new FinalizeLessonPlanReadyState(),
            new AddLessonSessionRuntime(),
        ];

        return migrations.SelectMany(migration => migration.UpOperations)
            .OfType<SqlOperation>()
            .Select(operation => operation.Sql)
            .Where(sql => sql.StartsWith("CREATE TRIGGER ", StringComparison.Ordinal)
                || sql.StartsWith("CREATE OR ALTER TRIGGER ", StringComparison.Ordinal))
            .ToHashSet(StringComparer.Ordinal);
    }

    private const string TimelineBackfill = """
        UPDATE [LessonPlanVersions]
        SET [UpdatedAtUtc] = [CreatedAtUtc]
        WHERE [UpdatedAtUtc] = '0001-01-01T00:00:00+00:00';
        """;

    protected override void Generate(SqlOperation operation, IModel? model, MigrationCommandListBuilder builder)
    {
        if (Options.HasFlag(MigrationsSqlGenerationOptions.Idempotent)
            && (HistoricalTriggers.Contains(operation.Sql) || operation.Sql == TimelineBackfill))
        {
            // Compile trigger DDL and the 9.5 backfill in a separate batch inside EF's history guard.
            var literal = operation.Sql.Replace("'", "''", StringComparison.Ordinal);
            base.Generate(new SqlOperation
            {
                Sql = $"EXEC(N'{literal}');",
                SuppressTransaction = operation.SuppressTransaction,
            }, model, builder);
            return;
        }

        base.Generate(operation, model, builder);
    }
}
