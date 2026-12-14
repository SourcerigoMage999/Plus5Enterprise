using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plus5.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLessonClosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessions_Lifecycle",
                table: "LessonSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations");

            migrationBuilder.CreateTable(
                name: "LessonClosures",
                columns: table => new
                {
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GoalOutcome = table.Column<int>(type: "int", nullable: false),
                    ClosureSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ObservedDifficulties = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FollowUpText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    HomeworkSuggestionText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonClosures", x => x.LessonSessionId);
                    table.CheckConstraint("CK_LessonClosures_GoalOutcome", "[GoalOutcome] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_LessonClosures_LessonSessions_LessonSessionId",
                        column: x => x.LessonSessionId,
                        principalTable: "LessonSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonClosureDispositions",
                columns: table => new
                {
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvidenceRootId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ExclusionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonClosureDispositions", x => new { x.LessonSessionId, x.AttemptId });
                    table.CheckConstraint("CK_LessonClosureDispositions_Exclusion", "[EvidenceRootId] IS NULL OR [ExclusionReason] IS NULL");
                    table.ForeignKey(
                        name: "FK_LessonClosureDispositions_EvidenceEvents_EvidenceRootId",
                        column: x => x.EvidenceRootId,
                        principalTable: "EvidenceEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonClosureDispositions_LessonClosures_LessonSessionId",
                        column: x => x.LessonSessionId,
                        principalTable: "LessonClosures",
                        principalColumn: "LessonSessionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonClosureDispositions_StudentAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "StudentAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessions_Lifecycle",
                table: "LessonSessions",
                sql: "([Status] = 1 AND [CompletedAtUtc] IS NULL AND [VoidedAtUtc] IS NULL AND [VoidReason] IS NULL) OR ([Status] = 2 AND [CompletedAtUtc] IS NOT NULL AND [VoidedAtUtc] IS NULL AND [VoidReason] IS NULL) OR ([Status] = 3 AND [VoidedAtUtc] IS NOT NULL AND [VoidReason] IS NOT NULL AND ([CompletedAtUtc] IS NULL OR [CompletedAtUtc] <= [VoidedAtUtc]))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations",
                sql: "[OperationType] BETWEEN 1 AND 11");

            migrationBuilder.CreateIndex(
                name: "IX_LessonClosureDispositions_AttemptId",
                table: "LessonClosureDispositions",
                column: "AttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonClosureDispositions_EvidenceRootId",
                table: "LessonClosureDispositions",
                column: "EvidenceRootId");

            CreateTrigger(migrationBuilder, """
                CREATE TRIGGER [dbo].[TR_LessonClosures_Immutable]
                ON [dbo].[LessonClosures] AFTER INSERT, UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted) OR EXISTS (
                        SELECT 1 FROM inserted i JOIN dbo.LessonSessions s ON s.Id = i.LessonSessionId
                        WHERE s.Status <> 1
                    )
                        THROW 51225, 'The closure snapshot is immutable and belongs to an in-progress lesson at creation.', 1;
                END
                """);

            CreateTrigger(migrationBuilder, """
                CREATE TRIGGER [dbo].[TR_LessonClosureDispositions_Immutable]
                ON [dbo].[LessonClosureDispositions] AFTER INSERT, UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted) OR EXISTS (
                        SELECT 1 FROM inserted i
                        JOIN dbo.LessonSessions s ON s.Id = i.LessonSessionId
                        JOIN dbo.StudentAttempts a ON a.Id = i.AttemptId
                        LEFT JOIN dbo.EvidenceEvents e ON e.Id = i.EvidenceRootId
                        WHERE s.Status <> 1 OR a.LessonSessionId <> i.LessonSessionId OR
                            (i.EvidenceRootId IS NOT NULL AND (
                                e.StudentId <> a.StudentId OR e.SourceId <> a.Id
                                OR e.SourceKind <> N'LESSON_QUICK_CHECK_ATTEMPT'
                                OR e.SupersedesEvidenceEventId IS NOT NULL))
                    )
                        THROW 51226, 'The closure manifest is immutable and requires same-lesson Attempt and Evidence provenance.', 1;
                END
                """);

            UpdateLifecycleTrigger(migrationBuilder, enabled: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.LessonClosures)
                    THROW 51227, 'Lesson Closure has recorded history. Downgrade requires an approved data migration.', 1;
                """);
            UpdateLifecycleTrigger(migrationBuilder, enabled: false);
            migrationBuilder.DropTable(
                name: "LessonClosureDispositions");

            migrationBuilder.DropTable(
                name: "LessonClosures");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessions_Lifecycle",
                table: "LessonSessions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessions_Lifecycle",
                table: "LessonSessions",
                sql: "([Status] = 1 AND [CompletedAtUtc] IS NULL AND [VoidedAtUtc] IS NULL AND [VoidReason] IS NULL) OR ([Status] = 2 AND [CompletedAtUtc] IS NOT NULL AND [VoidedAtUtc] IS NULL AND [VoidReason] IS NULL) OR ([Status] = 3 AND [CompletedAtUtc] IS NULL AND [VoidedAtUtc] IS NOT NULL AND [VoidReason] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations",
                sql: "[OperationType] BETWEEN 1 AND 9");
        }

        private static void UpdateLifecycleTrigger(MigrationBuilder migrationBuilder, bool enabled)
        {
            var lifecycle = enabled
                ? """
                    OR NOT ((d.Status = 1 AND i.Status IN (1, 2)) OR (d.Status = 2 AND i.Status = 3))
                    OR (d.Status = 2 AND (d.CompletedAtUtc <> i.CompletedAtUtc OR i.CompletedAtUtc IS NULL OR LEN(i.VoidReason) < 10))
                    OR i.LastCommittedAtUtc < d.LastCommittedAtUtc
                    """
                : "OR d.Status IN (2, 3) OR (i.Status <> d.Status AND NOT (d.Status = 1 AND i.Status IN (2, 3)))";
            var closureChecks = enabled
                ? """
                    IF EXISTS (
                        SELECT 1 FROM inserted i JOIN deleted d ON d.Id = i.Id WHERE i.Status <> d.Status AND
                            (NOT EXISTS (SELECT 1 FROM dbo.LessonClosures c WHERE c.LessonSessionId = i.Id)
                             OR (i.Status = 2 AND (
                                EXISTS (SELECT 1 FROM dbo.LessonSessionActivities a WHERE a.LessonSessionId = i.Id AND a.Status IN (1, 2, 3))
                                OR (i.CalendarSessionId IS NOT NULL AND NOT EXISTS (
                                    SELECT 1 FROM dbo.Sessions s WHERE s.Id = i.CalendarSessionId AND s.Status = 3))))
                             OR (i.Status = 3 AND EXISTS (
                                SELECT 1 FROM dbo.LessonClosureDispositions m
                                JOIN dbo.EvidenceEvents root ON root.Id = m.EvidenceRootId
                                JOIN dbo.EvidenceEvents e ON e.StudentId = root.StudentId
                                    AND e.SourceKind = root.SourceKind AND e.SourceId = root.SourceId
                                WHERE m.LessonSessionId = i.Id AND e.Kind <> 3
                                  AND NOT EXISTS (SELECT 1 FROM dbo.EvidenceEvents x WHERE x.SupersedesEvidenceEventId = e.Id)))
                            )
                    )
                        THROW 51228, 'The lesson transition requires its complete closure or Evidence invalidation.', 1;
                    """
                : string.Empty;
            CreateTrigger(migrationBuilder, $"""
                CREATE OR ALTER TRIGGER [dbo].[TR_LessonSessions_ProtectLifecycle]
                ON [dbo].[LessonSessions] AFTER UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1 FROM inserted i JOIN deleted d ON d.Id = i.Id
                        WHERE i.TeacherAccountId <> d.TeacherAccountId OR i.LessonPlanId <> d.LessonPlanId
                           OR i.LessonPlanVersionId <> d.LessonPlanVersionId
                           OR ISNULL(i.CalendarSessionId, '00000000-0000-0000-0000-000000000000') <> ISNULL(d.CalendarSessionId, '00000000-0000-0000-0000-000000000000')
                           OR ISNULL(i.StudentId, '00000000-0000-0000-0000-000000000000') <> ISNULL(d.StudentId, '00000000-0000-0000-0000-000000000000')
                           OR ISNULL(i.GroupId, '00000000-0000-0000-0000-000000000000') <> ISNULL(d.GroupId, '00000000-0000-0000-0000-000000000000')
                           OR ISNULL(i.ScheduledStartsAtUtc, '0001-01-01') <> ISNULL(d.ScheduledStartsAtUtc, '0001-01-01')
                           OR ISNULL(i.ScheduledEndsAtUtc, '0001-01-01') <> ISNULL(d.ScheduledEndsAtUtc, '0001-01-01')
                           OR ISNULL(i.ScheduledTimeZoneId, N'') <> ISNULL(d.ScheduledTimeZoneId, N'')
                           OR i.StartedAtUtc <> d.StartedAtUtc OR i.Revision <> d.Revision + 1
                           {lifecycle}
                    )
                        THROW 51201, 'LessonSession identity, anchor, snapshot, lifecycle, and revision are protected.', 1;
                    {closureChecks}
                END
                """);
        }

        private static void CreateTrigger(MigrationBuilder migrationBuilder, string sql) =>
            migrationBuilder.Sql("EXEC(N'" + sql.Replace("'", "''", StringComparison.Ordinal) + "');");
    }
}
