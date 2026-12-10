using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPracticalExercises : Migration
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
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TopicId = table.Column<int>(type: "int", nullable: false),
                    MaxScore = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    StarterFilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StarterFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    SampleResultFilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SampleResultFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CreatedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticalExercises", x => x.Id);
                    table.CheckConstraint("CK_PracticalExercises_MaxScore", "[MaxScore] > 0");
                    table.ForeignKey(
                        name: "FK_PracticalExercises_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "TopicId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GradingChecklists",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticalExerciseId = table.Column<int>(type: "int", nullable: false),
                    Criterion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Points = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    OrderIndex = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradingChecklists", x => x.Id);
                    table.CheckConstraint("CK_GradingChecklists_Points", "[Points] >= 0");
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
                    LearnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TotalScore = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    InstructorFeedback = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GradedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GradedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticalSubmissions", x => x.Id);
                    table.CheckConstraint("CK_PracticalSubmissions_TotalScore", "[TotalScore] IS NULL OR [TotalScore] >= 0");
                    table.ForeignKey(
                        name: "FK_PracticalSubmissions_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PracticalSubmissions_PracticalExercises_PracticalExerciseId",
                        column: x => x.PracticalExerciseId,
                        principalTable: "PracticalExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                    table.CheckConstraint("CK_SubmissionChecklistScores_Points", "[EarnedPoints] >= 0");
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
                name: "IX_PracticalExercises_CreatedById_CreatedAt",
                table: "PracticalExercises",
                columns: new[] { "CreatedById", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PracticalExercises_TopicId",
                table: "PracticalExercises",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticalSubmissions_LearnerId",
                table: "PracticalSubmissions",
                column: "LearnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticalSubmissions_PracticalExerciseId_LearnerId",
                table: "PracticalSubmissions",
                columns: new[] { "PracticalExerciseId", "LearnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionChecklistScores_GradingChecklistId",
                table: "SubmissionChecklistScores",
                column: "GradingChecklistId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionChecklistScores_PracticalSubmissionId_GradingChecklistId",
                table: "SubmissionChecklistScores",
                columns: new[] { "PracticalSubmissionId", "GradingChecklistId" },
                unique: true);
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
