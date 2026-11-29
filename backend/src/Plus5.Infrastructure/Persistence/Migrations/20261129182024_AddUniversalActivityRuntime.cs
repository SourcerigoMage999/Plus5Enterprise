using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CA1861 // EF Core generates array arguments for migration metadata.

namespace Plus5.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniversalActivityRuntime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations");

            migrationBuilder.DropIndex(
                name: "IX_LessonSessionActivityAssessableTaskVersions_LessonSessionActivityId_MaterialVersionId",
                table: "LessonSessionActivityAssessableTaskVersions");

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentAssessableTaskVersionId",
                table: "LessonSessionActivities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentMaterialVersionId",
                table: "LessonSessionActivities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FeedbackMode",
                table: "LessonSessionActivities",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FeedbackReleasedAtUtc",
                table: "LessonSessionActivities",
                type: "datetimeoffset(7)",
                precision: 7,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PausedAtUtc",
                table: "LessonSessionActivities",
                type: "datetimeoffset(7)",
                precision: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatusReason",
                table: "LessonSessionActivities",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_LessonSessionActivityAssessableTaskVersions_LessonSessionActivityId_MaterialVersionId_AssessableTaskVersionId",
                table: "LessonSessionActivityAssessableTaskVersions",
                columns: new[] { "LessonSessionActivityId", "MaterialVersionId", "AssessableTaskVersionId" });

            migrationBuilder.CreateTable(
                name: "LessonSessionActivityAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionActivityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    OldStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonSessionActivityAuditEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonSessionActivityAuditEvents_LessonSessionActivities_LessonSessionId_LessonSessionActivityId",
                        columns: x => new { x.LessonSessionId, x.LessonSessionActivityId },
                        principalTable: "LessonSessionActivities",
                        principalColumns: new[] { "LessonSessionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonSessionActivityAuditEvents_UserAccounts_TeacherAccountId",
                        column: x => x.TeacherAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonSessionActivityMaterialUsages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionActivityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    EndedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonSessionActivityMaterialUsages", x => x.Id);
                    table.UniqueConstraint("AK_LessonSessionActivityMaterialUsages_LessonSessionActivityId_MaterialVersionId_Id", x => new { x.LessonSessionActivityId, x.MaterialVersionId, x.Id });
                    table.CheckConstraint("CK_LessonSessionActivityMaterialUsages_Time", "[EndedAtUtc] IS NULL OR [EndedAtUtc] >= [StartedAtUtc]");
                    table.ForeignKey(
                        name: "FK_LessonSessionActivityMaterialUsages_LessonSessionActivities_LessonSessionId_LessonSessionActivityId",
                        columns: x => new { x.LessonSessionId, x.LessonSessionActivityId },
                        principalTable: "LessonSessionActivities",
                        principalColumns: new[] { "LessonSessionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonSessionActivityMaterialUsages_MaterialVersions_MaterialVersionId",
                        column: x => x.MaterialVersionId,
                        principalTable: "MaterialVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LessonSessionParticipants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CapturedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonSessionParticipants", x => x.Id);
                    table.UniqueConstraint("AK_LessonSessionParticipants_LessonSessionId_Id_StudentId", x => new { x.LessonSessionId, x.Id, x.StudentId });
                    table.ForeignKey(
                        name: "FK_LessonSessionParticipants_LessonSessions_TeacherAccountId_LessonSessionId",
                        columns: x => new { x.TeacherAccountId, x.LessonSessionId },
                        principalTable: "LessonSessions",
                        principalColumns: new[] { "TeacherAccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LessonSessionParticipants_Students_TeacherAccountId_StudentId",
                        columns: x => new { x.TeacherAccountId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "TeacherAccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentAttempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionActivityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionParticipantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialUsageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessableTaskVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    SelectedOptionKey = table.Column<string>(type: "nchar(1)", fixedLength: true, maxLength: 1, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    EarnedPoints = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MaxPoints = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ResponseTimeMilliseconds = table.Column<int>(type: "int", nullable: true),
                    ResponseTimeSource = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestHash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentAttempts", x => x.Id);
                    table.UniqueConstraint("AK_StudentAttempts_LessonSessionId_Id", x => new { x.LessonSessionId, x.Id });
                    table.CheckConstraint("CK_StudentAttempts_Number", "[AttemptNumber] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_StudentAttempts_Option", "LEN([SelectedOptionKey]) = 1 AND [SelectedOptionKey] LIKE '[A-H]'");
                    table.CheckConstraint("CK_StudentAttempts_Points", "[MaxPoints] > 0 AND [EarnedPoints] >= 0 AND [EarnedPoints] <= [MaxPoints]");
                    table.CheckConstraint("CK_StudentAttempts_ResponseTime", "([ResponseTimeMilliseconds] IS NULL AND [ResponseTimeSource] IS NULL) OR ([ResponseTimeMilliseconds] > 0 AND [ResponseTimeSource] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_StudentAttempts_LessonSessionActivities_LessonSessionId_LessonSessionActivityId",
                        columns: x => new { x.LessonSessionId, x.LessonSessionActivityId },
                        principalTable: "LessonSessionActivities",
                        principalColumns: new[] { "LessonSessionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttempts_LessonSessionActivityAssessableTaskVersions_LessonSessionActivityId_MaterialVersionId_AssessableTaskVersionId",
                        columns: x => new { x.LessonSessionActivityId, x.MaterialVersionId, x.AssessableTaskVersionId },
                        principalTable: "LessonSessionActivityAssessableTaskVersions",
                        principalColumns: new[] { "LessonSessionActivityId", "MaterialVersionId", "AssessableTaskVersionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttempts_LessonSessionActivityMaterialUsages_LessonSessionActivityId_MaterialVersionId_MaterialUsageId",
                        columns: x => new { x.LessonSessionActivityId, x.MaterialVersionId, x.MaterialUsageId },
                        principalTable: "LessonSessionActivityMaterialUsages",
                        principalColumns: new[] { "LessonSessionActivityId", "MaterialVersionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttempts_LessonSessionParticipants_LessonSessionId_LessonSessionParticipantId_StudentId",
                        columns: x => new { x.LessonSessionId, x.LessonSessionParticipantId, x.StudentId },
                        principalTable: "LessonSessionParticipants",
                        principalColumns: new[] { "LessonSessionId", "Id", "StudentId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentAttemptCorrections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SelectedOptionKey = table.Column<string>(type: "nchar(1)", fixedLength: true, maxLength: 1, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    EarnedPoints = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CorrectedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", precision: 7, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentAttemptCorrections", x => x.Id);
                    table.CheckConstraint("CK_StudentAttemptCorrections_Option", "LEN([SelectedOptionKey]) = 1 AND [SelectedOptionKey] LIKE '[A-H]'");
                    table.CheckConstraint("CK_StudentAttemptCorrections_Points", "[EarnedPoints] BETWEEN 0 AND 1");
                    table.ForeignKey(
                        name: "FK_StudentAttemptCorrections_StudentAttempts_LessonSessionId_StudentAttemptId",
                        columns: x => new { x.LessonSessionId, x.StudentAttemptId },
                        principalTable: "StudentAttempts",
                        principalColumns: new[] { "LessonSessionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttemptCorrections_UserAccounts_TeacherAccountId",
                        column: x => x.TeacherAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations",
                sql: "[OperationType] BETWEEN 1 AND 9");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivities_Id_CurrentMaterialVersionId_CurrentAssessableTaskVersionId",
                table: "LessonSessionActivities",
                columns: new[] { "Id", "CurrentMaterialVersionId", "CurrentAssessableTaskVersionId" });

            migrationBuilder.CreateIndex(
                name: "UX_LessonSessionActivities_Session_InProgress",
                table: "LessonSessionActivities",
                column: "LessonSessionId",
                unique: true,
                filter: "[Status] = 2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionActivities_CurrentTask",
                table: "LessonSessionActivities",
                sql: "([CurrentAssessableTaskVersionId] IS NULL) OR ([CurrentMaterialVersionId] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionActivities_FeedbackMode",
                table: "LessonSessionActivities",
                sql: "[FeedbackMode] IN (1, 2)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionActivities_FeedbackRelease",
                table: "LessonSessionActivities",
                sql: "[FeedbackReleasedAtUtc] IS NULL OR [FeedbackMode] = 2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionActivities_RuntimeLifecycle",
                table: "LessonSessionActivities",
                sql: "([Status] = 1 AND [StartedAtUtc] IS NULL AND [PausedAtUtc] IS NULL AND [CompletedAtUtc] IS NULL AND [StatusReason] IS NULL) OR ([Status] = 2 AND [StartedAtUtc] IS NOT NULL AND [PausedAtUtc] IS NULL AND [CompletedAtUtc] IS NULL AND [StatusReason] IS NULL) OR ([Status] = 3 AND [StartedAtUtc] IS NOT NULL AND [PausedAtUtc] IS NOT NULL AND [CompletedAtUtc] IS NULL AND [StatusReason] IS NULL) OR ([Status] = 4 AND [StartedAtUtc] IS NOT NULL AND [PausedAtUtc] IS NULL AND [CompletedAtUtc] IS NOT NULL AND [StatusReason] IS NULL) OR ([Status] = 5 AND [StartedAtUtc] IS NOT NULL AND [PausedAtUtc] IS NULL AND [CompletedAtUtc] IS NOT NULL AND [StatusReason] IS NOT NULL) OR ([Status] = 6 AND [PausedAtUtc] IS NULL AND [CompletedAtUtc] IS NOT NULL AND [StatusReason] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityAuditEvents_LessonSessionActivityId_OccurredAtUtc_Id",
                table: "LessonSessionActivityAuditEvents",
                columns: new[] { "LessonSessionActivityId", "OccurredAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityAuditEvents_LessonSessionId_LessonSessionActivityId",
                table: "LessonSessionActivityAuditEvents",
                columns: new[] { "LessonSessionId", "LessonSessionActivityId" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityAuditEvents_TeacherAccountId",
                table: "LessonSessionActivityAuditEvents",
                column: "TeacherAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityMaterialUsages_LessonSessionActivityId_StartedAtUtc_Id",
                table: "LessonSessionActivityMaterialUsages",
                columns: new[] { "LessonSessionActivityId", "StartedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityMaterialUsages_LessonSessionId_LessonSessionActivityId",
                table: "LessonSessionActivityMaterialUsages",
                columns: new[] { "LessonSessionId", "LessonSessionActivityId" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityMaterialUsages_MaterialVersionId",
                table: "LessonSessionActivityMaterialUsages",
                column: "MaterialVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_LessonSessionActivityMaterialUsages_Open",
                table: "LessonSessionActivityMaterialUsages",
                column: "LessonSessionActivityId",
                unique: true,
                filter: "[EndedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionParticipants_TeacherAccountId_LessonSessionId",
                table: "LessonSessionParticipants",
                columns: new[] { "TeacherAccountId", "LessonSessionId" });

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionParticipants_TeacherAccountId_StudentId",
                table: "LessonSessionParticipants",
                columns: new[] { "TeacherAccountId", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "UX_LessonSessionParticipants_Session_Student",
                table: "LessonSessionParticipants",
                columns: new[] { "LessonSessionId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttemptCorrections_LessonSessionId_OperationId",
                table: "StudentAttemptCorrections",
                columns: new[] { "LessonSessionId", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttemptCorrections_LessonSessionId_StudentAttemptId",
                table: "StudentAttemptCorrections",
                columns: new[] { "LessonSessionId", "StudentAttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttemptCorrections_StudentAttemptId_CorrectedAtUtc_Id",
                table: "StudentAttemptCorrections",
                columns: new[] { "StudentAttemptId", "CorrectedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttemptCorrections_TeacherAccountId",
                table: "StudentAttemptCorrections",
                column: "TeacherAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttempts_LessonSessionActivityId_MaterialVersionId_AssessableTaskVersionId",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionActivityId", "MaterialVersionId", "AssessableTaskVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttempts_LessonSessionActivityId_MaterialVersionId_MaterialUsageId",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionActivityId", "MaterialVersionId", "MaterialUsageId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttempts_LessonSessionId_LessonSessionActivityId",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionId", "LessonSessionActivityId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttempts_LessonSessionId_LessonSessionParticipantId_StudentId",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionId", "LessonSessionParticipantId", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "UX_StudentAttempts_Activity_Student_Task_Number",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionActivityId", "StudentId", "AssessableTaskVersionId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_StudentAttempts_Session_Operation",
                table: "StudentAttempts",
                columns: new[] { "LessonSessionId", "OperationId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LessonSessionActivities_LessonSessionActivityAssessableTaskVersions_Id_CurrentMaterialVersionId_CurrentAssessableTaskVersion~",
                table: "LessonSessionActivities",
                columns: new[] { "Id", "CurrentMaterialVersionId", "CurrentAssessableTaskVersionId" },
                principalTable: "LessonSessionActivityAssessableTaskVersions",
                principalColumns: new[] { "LessonSessionActivityId", "MaterialVersionId", "AssessableTaskVersionId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                INSERT INTO dbo.LessonSessionParticipants (Id, LessonSessionId, TeacherAccountId, StudentId, CapturedAtUtc)
                SELECT NEWID(), session.Id, session.TeacherAccountId, session.StudentId, session.StartedAtUtc
                FROM dbo.LessonSessions session WHERE session.StudentId IS NOT NULL
                UNION ALL
                SELECT NEWID(), session.Id, session.TeacherAccountId, membership.StudentId, session.StartedAtUtc
                FROM dbo.LessonSessions session
                CROSS APPLY (
                    SELECT DISTINCT entry.StudentId FROM dbo.GroupMemberships entry
                    WHERE entry.TeacherAccountId = session.TeacherAccountId AND entry.GroupId = session.GroupId
                      AND entry.JoinedAtUtc <= session.StartedAtUtc
                      AND (entry.LeftAtUtc IS NULL OR entry.LeftAtUtc > session.StartedAtUtc)
                ) membership;
                """);

            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER dbo.TR_LessonSessionParticipants_Immutable ON dbo.LessonSessionParticipants
                AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted)
                        THROW 51225, ''Lesson Session participants are immutable.'', 1;
                END');
                EXEC(N'CREATE TRIGGER dbo.TR_LessonSessionActivities_ProtectRuntime ON dbo.LessonSessionActivities
                AFTER UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1 FROM inserted i JOIN deleted d ON i.Id = d.Id
                        WHERE (i.Status <> d.Status AND NOT (
                               (d.Status = 1 AND i.Status IN (2, 6))
                            OR (d.Status = 2 AND i.Status IN (3, 4, 5, 6))
                            OR (d.Status = 3 AND i.Status IN (2, 4, 5, 6))))
                           OR (d.StartedAtUtc IS NOT NULL AND
                               (i.StartedAtUtc IS NULL OR i.StartedAtUtc <> d.StartedAtUtc))
                           OR (d.Status <> 1 AND i.FeedbackMode <> d.FeedbackMode)
                           OR (d.FeedbackReleasedAtUtc IS NOT NULL AND
                               (i.FeedbackReleasedAtUtc IS NULL OR i.FeedbackReleasedAtUtc <> d.FeedbackReleasedAtUtc))
                           OR (d.Status IN (4, 5, 6) AND (
                               i.CompletedAtUtc <> d.CompletedAtUtc
                               OR ISNULL(i.StatusReason, N'''') <> ISNULL(d.StatusReason, N'''')
                               OR ISNULL(i.CurrentMaterialVersionId, ''00000000-0000-0000-0000-000000000000'')
                                  <> ISNULL(d.CurrentMaterialVersionId, ''00000000-0000-0000-0000-000000000000'')
                               OR ISNULL(i.CurrentAssessableTaskVersionId, ''00000000-0000-0000-0000-000000000000'')
                                  <> ISNULL(d.CurrentAssessableTaskVersionId, ''00000000-0000-0000-0000-000000000000'')))
                    )
                        THROW 51221, ''Invalid activity lifecycle transition.'', 1;
                END');
                EXEC(N'CREATE TRIGGER dbo.TR_LessonSessionActivityMaterialUsages_ProtectHistory
                ON dbo.LessonSessionActivityMaterialUsages AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON i.Id = d.Id
                        WHERE i.Id IS NULL OR d.EndedAtUtc IS NOT NULL OR i.EndedAtUtc IS NULL
                           OR i.LessonSessionId <> d.LessonSessionId OR i.LessonSessionActivityId <> d.LessonSessionActivityId
                           OR i.MaterialVersionId <> d.MaterialVersionId OR i.StartedAtUtc <> d.StartedAtUtc)
                        THROW 51222, ''Material usage can only be closed once.'', 1;
                END');
                EXEC(N'CREATE TRIGGER dbo.TR_StudentAttempts_ProtectIntegrity ON dbo.StudentAttempts
                AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted)
                        THROW 51223, ''Student attempts are immutable.'', 1;
                    IF EXISTS (
                        SELECT 1 FROM inserted i
                        JOIN dbo.AssessableTaskVersions task ON task.Id = i.AssessableTaskVersionId
                        JOIN dbo.LessonSessionActivityMaterialUsages usage ON usage.Id = i.MaterialUsageId
                        JOIN dbo.LessonSessionActivities activity ON activity.Id = i.LessonSessionActivityId
                        JOIN dbo.LessonSessions session ON session.Id = i.LessonSessionId
                        WHERE task.TaskTypeCode <> ''SINGLE_CHOICE_QUICK_CHECK''
                           OR activity.Status <> 2 OR session.Status <> 1 OR usage.EndedAtUtc IS NOT NULL
                           OR activity.CurrentAssessableTaskVersionId IS NULL
                           OR activity.CurrentAssessableTaskVersionId <> i.AssessableTaskVersionId
                           OR i.MaxPoints <> task.MaxPoints OR i.ResponseTimeMilliseconds IS NOT NULL
                           OR i.IsCorrect <> IIF(task.CorrectAnswer = i.SelectedOptionKey, 1, 0)
                           OR i.EarnedPoints <> IIF(i.IsCorrect = 1, task.MaxPoints, 0)
                           OR NOT EXISTS (SELECT 1 FROM OPENJSON(task.AuthoringPayloadJson, ''$.options'') options
                               WHERE JSON_VALUE(options.value, ''$.key'') COLLATE Latin1_General_100_BIN2
                                  = i.SelectedOptionKey COLLATE Latin1_General_100_BIN2)
                           OR i.AttemptNumber <> 1 + (
                               SELECT COUNT(*) FROM dbo.StudentAttempts prior
                               WHERE prior.LessonSessionActivityId = i.LessonSessionActivityId
                                 AND prior.StudentId = i.StudentId AND prior.AssessableTaskVersionId = i.AssessableTaskVersionId
                                 AND prior.AttemptNumber < i.AttemptNumber)
                           OR EXISTS (
                               SELECT 1 FROM dbo.StudentAttempts prior
                               OUTER APPLY (SELECT TOP (1) correction.IsCorrect FROM dbo.StudentAttemptCorrections correction
                                   WHERE correction.StudentAttemptId = prior.Id
                                   ORDER BY correction.CorrectedAtUtc DESC, correction.Id DESC) latest
                               WHERE prior.LessonSessionActivityId = i.LessonSessionActivityId
                                 AND prior.StudentId = i.StudentId AND prior.AssessableTaskVersionId = i.AssessableTaskVersionId
                                 AND prior.AttemptNumber < i.AttemptNumber AND COALESCE(latest.IsCorrect, prior.IsCorrect) = 1)
                    )
                        THROW 51224, ''Student attempt violates the runtime task contract.'', 1;
                END');
                EXEC(N'CREATE TRIGGER dbo.TR_StudentAttemptCorrections_AppendOnly ON dbo.StudentAttemptCorrections
                AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted)
                        THROW 51226, ''Corrections are append-only.'', 1;
                    IF EXISTS (
                        SELECT 1 FROM inserted i
                        JOIN dbo.StudentAttempts attempt ON attempt.Id = i.StudentAttemptId
                        JOIN dbo.AssessableTaskVersions task ON task.Id = attempt.AssessableTaskVersionId
                        JOIN dbo.LessonSessions session ON session.Id = i.LessonSessionId
                        WHERE i.TeacherAccountId <> session.TeacherAccountId OR session.Status <> 1
                           OR i.CorrectedAtUtc < attempt.SubmittedAtUtc
                           OR i.IsCorrect <> IIF(task.CorrectAnswer = i.SelectedOptionKey, 1, 0)
                           OR i.EarnedPoints <> IIF(i.IsCorrect = 1, task.MaxPoints, 0)
                           OR NOT EXISTS (SELECT 1 FROM OPENJSON(task.AuthoringPayloadJson, ''$.options'') options
                               WHERE JSON_VALUE(options.value, ''$.key'') COLLATE Latin1_General_100_BIN2
                                  = i.SelectedOptionKey COLLATE Latin1_General_100_BIN2)
                    )
                        THROW 51227, ''Correction violates the original task contract.'', 1;
                END');
                EXEC(N'CREATE TRIGGER dbo.TR_LessonSessionActivityAuditEvents_AppendOnly ON dbo.LessonSessionActivityAuditEvents
                AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted)
                        THROW 51228, ''Runtime audit events are append-only.'', 1;
                END');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS dbo.TR_LessonSessionActivities_ProtectRuntime;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_LessonSessionActivities_LessonSessionActivityAssessableTaskVersions_Id_CurrentMaterialVersionId_CurrentAssessableTaskVersion~",
                table: "LessonSessionActivities");

            migrationBuilder.DropTable(
                name: "LessonSessionActivityAuditEvents");

            migrationBuilder.DropTable(
                name: "StudentAttemptCorrections");

            migrationBuilder.DropTable(
                name: "StudentAttempts");

            migrationBuilder.DropTable(
                name: "LessonSessionActivityMaterialUsages");

            migrationBuilder.DropTable(
                name: "LessonSessionParticipants");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LessonSessionActivityAssessableTaskVersions_LessonSessionActivityId_MaterialVersionId_AssessableTaskVersionId",
                table: "LessonSessionActivityAssessableTaskVersions");

            migrationBuilder.DropIndex(
                name: "IX_LessonSessionActivities_Id_CurrentMaterialVersionId_CurrentAssessableTaskVersionId",
                table: "LessonSessionActivities");

            migrationBuilder.DropIndex(
                name: "UX_LessonSessionActivities_Session_InProgress",
                table: "LessonSessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionActivities_CurrentTask",
                table: "LessonSessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionActivities_FeedbackMode",
                table: "LessonSessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionActivities_FeedbackRelease",
                table: "LessonSessionActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonSessionActivities_RuntimeLifecycle",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "CurrentAssessableTaskVersionId",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "CurrentMaterialVersionId",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "FeedbackMode",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "FeedbackReleasedAtUtc",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "PausedAtUtc",
                table: "LessonSessionActivities");

            migrationBuilder.DropColumn(
                name: "StatusReason",
                table: "LessonSessionActivities");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonSessionOperations_Type",
                table: "LessonSessionOperations",
                sql: "[OperationType] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSessionActivityAssessableTaskVersions_LessonSessionActivityId_MaterialVersionId",
                table: "LessonSessionActivityAssessableTaskVersions",
                columns: new[] { "LessonSessionActivityId", "MaterialVersionId" });
        }
    }
}
