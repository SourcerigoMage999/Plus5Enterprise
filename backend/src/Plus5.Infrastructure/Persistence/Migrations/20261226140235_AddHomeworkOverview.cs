using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plus5.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeworkOverview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HomeworkAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    GroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceLessonSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Revision = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkAssignments", x => x.Id);
                    table.UniqueConstraint("AK_HomeworkAssignments_TeacherAccountId_Id", x => new { x.TeacherAccountId, x.Id });
                    table.CheckConstraint("CK_Homework_State", "[Revision] > 0 AND LEN(TRIM([Title])) > 0 AND [ChangedAtUtc] >= [CreatedAtUtc] AND\n(([Status] IN (1,4) AND [AssignedAtUtc] IS NULL AND [DueAtUtc] IS NULL) OR\n ([Status] IN (2,3,4) AND [AssignedAtUtc] IS NOT NULL AND [AssignedAtUtc] >= [CreatedAtUtc]\n AND [ChangedAtUtc] >= [AssignedAtUtc] AND ([DueAtUtc] IS NULL OR [DueAtUtc] > [AssignedAtUtc])))");
                    table.ForeignKey(
                        name: "FK_HomeworkAssignments_Groups_TeacherAccountId_GroupId",
                        columns: x => new { x.TeacherAccountId, x.GroupId },
                        principalTable: "Groups",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkAssignments_LessonSessions_TeacherAccountId_SourceLessonSessionId",
                        columns: x => new { x.TeacherAccountId, x.SourceLessonSessionId },
                        principalTable: "LessonSessions",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkAssignments_UserAccounts_TeacherAccountId",
                        column: x => x.TeacherAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HomeworkAssignmentRecipients",
                columns: table => new
                {
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkAssignmentRecipients", x => new { x.TeacherAccountId, x.AssignmentId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_HomeworkAssignmentRecipients_HomeworkAssignments_TeacherAccountId_AssignmentId",
                        columns: x => new { x.TeacherAccountId, x.AssignmentId },
                        principalTable: "HomeworkAssignments",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HomeworkAssignmentRecipients_Students_TeacherAccountId_StudentId",
                        columns: x => new { x.TeacherAccountId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: ["TeacherAccountId", "Id"],
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HomeworkSubmissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TeacherAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomeworkSubmissions", x => x.Id);
                    table.CheckConstraint("CK_Homework_Review", "[ReviewedAtUtc] IS NULL OR ([SubmittedAtUtc] IS NOT NULL AND [ReviewedAtUtc] >= [SubmittedAtUtc])");
                    table.ForeignKey(
                        name: "FK_HomeworkSubmissions_HomeworkAssignmentRecipients_TeacherAccountId_AssignmentId_StudentId",
                        columns: x => new { x.TeacherAccountId, x.AssignmentId, x.StudentId },
                        principalTable: "HomeworkAssignmentRecipients",
                        principalColumns: ["TeacherAccountId", "AssignmentId", "StudentId"],
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignmentRecipients_TeacherAccountId_StudentId",
                table: "HomeworkAssignmentRecipients",
                columns: ["TeacherAccountId", "StudentId"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_TeacherAccountId_AssignedAtUtc_Id",
                table: "HomeworkAssignments",
                columns: ["TeacherAccountId", "AssignedAtUtc", "Id"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_TeacherAccountId_GroupId",
                table: "HomeworkAssignments",
                columns: ["TeacherAccountId", "GroupId"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_TeacherAccountId_SourceLessonSessionId",
                table: "HomeworkAssignments",
                columns: ["TeacherAccountId", "SourceLessonSessionId"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkAssignments_TeacherAccountId_Status_DueAtUtc_Id",
                table: "HomeworkAssignments",
                columns: ["TeacherAccountId", "Status", "DueAtUtc", "Id"]);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissions_AssignmentId_StudentId",
                table: "HomeworkSubmissions",
                columns: ["AssignmentId", "StudentId"],
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissions_TeacherAccountId_AssignmentId_StudentId",
                table: "HomeworkSubmissions",
                columns: ["TeacherAccountId", "AssignmentId", "StudentId"],
                unique: true);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkAssignments_Context ON HomeworkAssignments AFTER INSERT, UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1 FROM inserted i LEFT JOIN deleted d ON d.Id=i.Id
                        LEFT JOIN LessonSessions s ON s.Id=i.SourceLessonSessionId
                        WHERE (d.Id IS NULL AND (i.Status<>1 OR (i.SourceLessonSessionId IS NOT NULL AND s.Status<>2)))
                           OR (d.Id IS NOT NULL AND (d.Status IN (3,4) OR i.Revision<=d.Revision
                               OR (d.Status=2 AND i.Status=1) OR (d.Status=1 AND i.Status=3)
                               OR EXISTS (SELECT i.TeacherAccountId,i.GroupId,i.SourceLessonSessionId,i.CreatedAtUtc
                                          EXCEPT SELECT d.TeacherAccountId,d.GroupId,d.SourceLessonSessionId,d.CreatedAtUtc)))
                           OR (i.Status=2 AND (NOT EXISTS (SELECT 1 FROM HomeworkAssignmentRecipients r WHERE r.AssignmentId=i.Id)
                               OR (i.GroupId IS NULL AND (SELECT COUNT(*) FROM HomeworkAssignmentRecipients r WHERE r.AssignmentId=i.Id)>1)
                               OR (d.Status=1 AND i.SourceLessonSessionId IS NOT NULL AND s.Status<>2))))
                        THROW 52101, ''Invalid homework context or activation.'', 1;
                END')
                """);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkRecipients_Freeze ON HomeworkAssignmentRecipients AFTER INSERT, UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1 FROM (SELECT AssignmentId,StudentId FROM inserted UNION SELECT AssignmentId,StudentId FROM deleted) r
                        JOIN HomeworkAssignments a WITH (UPDLOCK,HOLDLOCK) ON a.Id=r.AssignmentId
                        WHERE a.Status<>1 OR (a.SourceLessonSessionId IS NOT NULL AND NOT EXISTS
                          (SELECT 1 FROM LessonSessionParticipants p WHERE p.LessonSessionId=a.SourceLessonSessionId
                           AND p.TeacherAccountId=a.TeacherAccountId AND p.StudentId=r.StudentId)))
                        THROW 52102, ''Invalid homework recipient snapshot.'', 1;
                END')
                """);
            migrationBuilder.Sql("""
                EXEC(N'CREATE TRIGGER TR_HomeworkSubmissions_Time ON HomeworkSubmissions AFTER INSERT, UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM inserted i JOIN HomeworkAssignments a ON i.AssignmentId=a.Id
                               WHERE a.Status<>2 OR i.SubmittedAtUtc<a.AssignedAtUtc)
                        THROW 52103, ''Invalid submission context.'', 1;
                END')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HomeworkSubmissions");

            migrationBuilder.DropTable(
                name: "HomeworkAssignmentRecipients");

            migrationBuilder.DropTable(
                name: "HomeworkAssignments");
        }
    }
}
