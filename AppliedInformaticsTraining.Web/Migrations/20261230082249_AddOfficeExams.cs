using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOfficeExams : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OfficeExamAttempts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamKey = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    LearnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DeadlineAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsAutoSubmitted = table.Column<bool>(type: "bit", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    CorrectTasks = table.Column<int>(type: "int", nullable: false),
                    TotalTasks = table.Column<int>(type: "int", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfficeExamAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfficeExamAttempts_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OfficeExamFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttemptId = table.Column<int>(type: "int", nullable: false),
                    ProjectNumber = table.Column<int>(type: "int", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfficeExamFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfficeExamFiles_OfficeExamAttempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "OfficeExamAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OfficeExamAttempts_SubmittedAt_DeadlineAt",
                table: "OfficeExamAttempts",
                columns: new[] { "SubmittedAt", "DeadlineAt" });

            migrationBuilder.CreateIndex(
                name: "UX_OfficeExamAttempts_Running",
                table: "OfficeExamAttempts",
                columns: new[] { "LearnerId", "ExamKey" },
                unique: true,
                filter: "[SubmittedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfficeExamFiles_AttemptId_ProjectNumber",
                table: "OfficeExamFiles",
                columns: new[] { "AttemptId", "ProjectNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OfficeExamFiles");

            migrationBuilder.DropTable(
                name: "OfficeExamAttempts");
        }
    }
}
