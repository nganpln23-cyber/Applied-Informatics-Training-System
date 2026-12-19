using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyGamesAndQuickQuiz : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuickQuizRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TopicId = table.Column<int>(type: "int", nullable: false),
                    LearnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    QuestionIds = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TimeLimitSeconds = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnswersJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Correct = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<int>(type: "int", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuickQuizRuns", x => x.Id);
                    table.CheckConstraint("CK_QuickQuizRuns_Score", "[Correct] >= 0 AND [Correct] <= [Total] AND [Score] >= 0");
                    table.ForeignKey(
                        name: "FK_QuickQuizRuns_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QuickQuizRuns_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "TopicId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyGames",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TopicId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    CreatedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGames", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGames_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyGames_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "TopicId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudyGameItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    Prompt = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsTrue = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGameItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGameItems_StudyGames_GameId",
                        column: x => x.GameId,
                        principalTable: "StudyGames",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StudyGamePlays",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GameId = table.Column<int>(type: "int", nullable: false),
                    LearnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Correct = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<int>(type: "int", nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGamePlays", x => x.Id);
                    table.CheckConstraint("CK_StudyGamePlays_Score", "[Correct] >= 0 AND [Correct] <= [Total]");
                    table.ForeignKey(
                        name: "FK_StudyGamePlays_AspNetUsers_LearnerId",
                        column: x => x.LearnerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyGamePlays_StudyGames_GameId",
                        column: x => x.GameId,
                        principalTable: "StudyGames",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuickQuizRuns_LearnerId_StartedAt",
                table: "QuickQuizRuns",
                columns: new[] { "LearnerId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QuickQuizRuns_TopicId_SubmittedAt_Score",
                table: "QuickQuizRuns",
                columns: new[] { "TopicId", "SubmittedAt", "Score" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyGameItems_GameId_DisplayOrder",
                table: "StudyGameItems",
                columns: new[] { "GameId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyGamePlays_GameId_LearnerId",
                table: "StudyGamePlays",
                columns: new[] { "GameId", "LearnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyGamePlays_LearnerId",
                table: "StudyGamePlays",
                column: "LearnerId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGames_CreatedById",
                table: "StudyGames",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGames_TopicId_Type",
                table: "StudyGames",
                columns: new[] { "TopicId", "Type" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuickQuizRuns");

            migrationBuilder.DropTable(
                name: "StudyGameItems");

            migrationBuilder.DropTable(
                name: "StudyGamePlays");

            migrationBuilder.DropTable(
                name: "StudyGames");
        }
    }
}
