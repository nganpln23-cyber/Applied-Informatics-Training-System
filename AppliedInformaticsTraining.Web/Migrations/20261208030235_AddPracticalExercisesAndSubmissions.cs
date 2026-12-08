using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPracticalExercisesAndSubmissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PracticalExercises",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TopicId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StarterFileUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StarterFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    SampleResultUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SampleResultName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    TimeLimitMinutes = table.Column<int>(type: "int", nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticalExercises", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GradingChecklists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticalExerciseId = table.Column<int>(type: "int", nullable: false),
                    CriterionName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MaxPoints = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradingChecklists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GradingChecklists_PracticalExercises_PracticalExerciseId",
                        column: x => x.PracticalExerciseId,
                        principalTable: "PracticalExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PracticalSubmissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticalExerciseId = table.Column<int>(type: "int", nullable: false),
                    LearnerId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExamAttemptId = table.Column<int>(type: "int", nullable: true),
                    SubmittedFileUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TotalScore = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    InstructorComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GradedById = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GradedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticalSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PracticalSubmissions_PracticalExercises_PracticalExerciseId",
                        column: x => x.PracticalExerciseId,
                        principalTable: "PracticalExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubmissionChecklistScores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticalSubmissionId = table.Column<int>(type: "int", nullable: false),
                    GradingChecklistId = table.Column<int>(type: "int", nullable: false),
                    EarnedPoints = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionChecklistScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubmissionChecklistScores_GradingChecklists_GradingChecklistId",
                        column: x => x.GradingChecklistId,
                        principalTable: "GradingChecklists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubmissionChecklistScores_PracticalSubmissions_PracticalSubmissionId",
                        column: x => x.PracticalSubmissionId,
                        principalTable: "PracticalSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GradingChecklists_PracticalExerciseId",
                table: "GradingChecklists",
                column: "PracticalExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticalSubmissions_PracticalExerciseId",
                table: "PracticalSubmissions",
                column: "PracticalExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionChecklistScores_GradingChecklistId",
                table: "SubmissionChecklistScores",
                column: "GradingChecklistId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionChecklistScores_PracticalSubmissionId",
                table: "SubmissionChecklistScores",
                column: "PracticalSubmissionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SubmissionChecklistScores");

            migrationBuilder.DropTable(
                name: "GradingChecklists");

            migrationBuilder.DropTable(
                name: "PracticalSubmissions");

            migrationBuilder.DropTable(
                name: "PracticalExercises");
        }
    }
}
