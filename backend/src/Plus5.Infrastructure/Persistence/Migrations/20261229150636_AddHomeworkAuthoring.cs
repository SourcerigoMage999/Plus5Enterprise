using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plus5.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeworkAuthoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Goal",
                table: "HomeworkAssignments",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Instructions",
                table: "HomeworkAssignments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PlannedDueAtUtc",
                table: "HomeworkAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HomeworkContentItems",
                columns: table => new
                {
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    MaterialVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessableTaskVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkContentItems", x => new { x.TeacherAccountId, x.AssignmentId, x.Position });
                    table.CheckConstraint("CK_HomeworkContentItems_Position", "[Position] BETWEEN 0 AND 19");
                    table.ForeignKey(
                        name: "FK_HomeworkContentItems_AssessableTaskVersions_MaterialVersionId_AssessableTaskVersionId",
                        columns: x => new { x.MaterialVersionId, x.AssessableTaskVersionId },
                        principalTable: "AssessableTaskVersions",
                        principalColumns: ["MaterialVersionId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkContentItems_HomeworkAssignments_TeacherAccountId_AssignmentId",
                        columns: x => new { x.TeacherAccountId, x.AssignmentId },
                        principalTable: "HomeworkAssignments",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkContentItems_MaterialVersions_MaterialVersionId",
                        column: x => x.MaterialVersionId,
                        principalTable: "MaterialVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HomeworkDeadlineChanges",
                columns: table => new
                {
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PreviousDueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    NewDueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkDeadlineChanges", x => new { x.TeacherAccountId, x.AssignmentId, x.Revision });
                    table.CheckConstraint("CK_HomeworkDeadlineChanges_Reason", "LEN(TRIM([Reason])) > 0 AND [Revision] > 1");
                    table.ForeignKey(
                        name: "FK_HomeworkDeadlineChanges_HomeworkAssignments_TeacherAccountId_AssignmentId",
                        columns: x => new { x.TeacherAccountId, x.AssignmentId },
                        principalTable: "HomeworkAssignments",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HomeworkOperations",
                columns: table => new
                {
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Command = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Fingerprint = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkOperations", x => new { x.TeacherAccountId, x.OperationId });
                    table.ForeignKey(
                        name: "FK_HomeworkOperations_HomeworkAssignments_TeacherAccountId_AssignmentId",
                        columns: x => new { x.TeacherAccountId, x.AssignmentId },
                        principalTable: "HomeworkAssignments",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkOperations_HomeworkAssignments_TeacherAccountId_OriginalId",
                        columns: x => new { x.TeacherAccountId, x.OriginalId },
                        principalTable: "HomeworkAssignments",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Homework_PlannedDue",
                table: "HomeworkAssignments",
                sql: "[Status] = 1 OR [PlannedDueAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkContentItems_MaterialVersionId_AssessableTaskVersionId",
                table: "HomeworkContentItems",
                columns: ["MaterialVersionId", "AssessableTaskVersionId"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkOperations_RecordedAtUtc",
                table: "HomeworkOperations",
                column: "RecordedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkOperations_TeacherAccountId_AssignmentId",
                table: "HomeworkOperations",
                columns: ["TeacherAccountId", "AssignmentId"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkOperations_TeacherAccountId_OriginalId",
                table: "HomeworkOperations",
                columns: ["TeacherAccountId", "OriginalId"]);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkAssignments_Content ON HomeworkAssignments AFTER UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.Id=i.Id
                        WHERE d.Status=2 AND EXISTS (
                            SELECT i.Title COLLATE Latin1_General_100_BIN2, i.Goal COLLATE Latin1_General_100_BIN2,
                                i.Instructions COLLATE Latin1_General_100_BIN2, i.AssignedAtUtc
                            EXCEPT SELECT d.Title, d.Goal, d.Instructions, d.AssignedAtUtc))
                        THROW 52104, ''Active homework content is immutable.'', 1;
                END')
                """);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkContentItems_Freeze ON HomeworkContentItems AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM (SELECT AssignmentId FROM inserted UNION SELECT AssignmentId FROM deleted) i
                        JOIN HomeworkAssignments a WITH (UPDLOCK,HOLDLOCK) ON a.Id=i.AssignmentId WHERE a.Status<>1)
                        THROW 52105, ''Homework versions are frozen.'', 1;
                    IF EXISTS (SELECT 1 FROM inserted i JOIN MaterialVersions v ON v.Id=i.MaterialVersionId
                        JOIN Materials m ON m.Id=v.MaterialId WHERE m.OwnerTeacherId<>i.TeacherAccountId)
                        THROW 52106, ''Invalid material context.'', 1;
                END')
                """);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkDeadlineChanges_Immutable ON HomeworkDeadlineChanges AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted) OR EXISTS (
                        SELECT 1 FROM inserted i JOIN HomeworkAssignments a ON i.AssignmentId=a.Id
                        WHERE a.Status<>2 OR a.Revision<>i.Revision OR a.ChangedAtUtc<>i.ChangedAtUtc
                           OR EXISTS (SELECT a.DueAtUtc EXCEPT SELECT i.NewDueAtUtc))
                        THROW 52107, ''Invalid deadline audit.'', 1;
                END')
                """);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkOperations_Protect ON HomeworkOperations AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM inserted) OR EXISTS (SELECT 1 FROM deleted
                        WHERE RecordedAtUtc>DATEADD(day,-90,SYSUTCDATETIME()))
                        THROW 52108, ''Homework receipt is protected.'', 1;
                END')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_HomeworkAssignments_Content;");
            migrationBuilder.DropTable(
                name: "HomeworkContentItems");

            migrationBuilder.DropTable(
                name: "HomeworkDeadlineChanges");

            migrationBuilder.DropTable(
                name: "HomeworkOperations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Homework_PlannedDue",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "Goal",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "Instructions",
                table: "HomeworkAssignments");

            migrationBuilder.DropColumn(
                name: "PlannedDueAtUtc",
                table: "HomeworkAssignments");
        }
    }
}
