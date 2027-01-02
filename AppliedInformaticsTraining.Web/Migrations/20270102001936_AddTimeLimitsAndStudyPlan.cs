using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddTimeLimitsAndStudyPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimeLimitMinutes",
                table: "PracticalExercises",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CheckRule",
                table: "GradingChecklists",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TimeSpentSeconds",
                table: "AttemptQuestions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PracticalStarts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticalExerciseId = table.Column<int>(type: "int", nullable: false),
                    LearnerId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticalStarts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PracticalStarts_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PracticalStarts_PracticalExercises_PracticalExerciseId",
                        column: x => x.PracticalExerciseId,
                        principalTable: "PracticalExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudyPlans",
                columns: table => new
                {
                    StudyPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LearnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TargetDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlans", x => x.StudyPlanId);
                    table.ForeignKey(
                        name: "FK_StudyPlans_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudyPlanItems",
                columns: table => new
                {
                    StudyPlanItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudyPlanId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<DateOnly>(type: "date", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    TopicId = table.Column<int>(type: "int", nullable: true),
                    QuestionTarget = table.Column<int>(type: "int", nullable: false),
                    DoneAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlanItems", x => x.StudyPlanItemId);
                    table.ForeignKey(
                        name: "FK_StudyPlanItems_StudyPlans_StudyPlanId",
                        column: x => x.StudyPlanId,
                        principalTable: "StudyPlans",
                        principalColumn: "StudyPlanId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyPlanItems_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "TopicId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PracticalExercises_TimeLimit",
                table: "PracticalExercises",
                sql: "[TimeLimitMinutes] IS NULL OR [TimeLimitMinutes] BETWEEN 1 AND 600");

            migrationBuilder.CreateIndex(
                name: "IX_PracticalStarts_LearnerId",
                table: "PracticalStarts",
                column: "LearnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticalStarts_PracticalExerciseId_LearnerId",
                table: "PracticalStarts",
                columns: new[] { "PracticalExerciseId", "LearnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanItems_StudyPlanId_Day",
                table: "StudyPlanItems",
                columns: new[] { "StudyPlanId", "Day" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlanItems_TopicId",
                table: "StudyPlanItems",
                column: "TopicId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_LearnerId",
                table: "StudyPlans",
                column: "LearnerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PracticalStarts");

            migrationBuilder.DropTable(
                name: "StudyPlanItems");

            migrationBuilder.DropTable(
                name: "StudyPlans");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PracticalExercises_TimeLimit",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "TimeLimitMinutes",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "CheckRule",
                table: "GradingChecklists");

            migrationBuilder.DropColumn(
                name: "TimeSpentSeconds",
                table: "AttemptQuestions");
        }
    }
}
