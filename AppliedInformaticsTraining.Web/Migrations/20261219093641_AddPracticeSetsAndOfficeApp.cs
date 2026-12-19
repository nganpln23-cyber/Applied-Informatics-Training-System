using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPracticeSetsAndOfficeApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OfficeApp",
                table: "PracticalExercises",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SolutionNote",
                table: "PracticalExercises",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            // Existing exercises: derive the Office application from their module name (Word when unknown).
            migrationBuilder.Sql(@"
UPDATE pe SET OfficeApp = CASE
    WHEN m.Name LIKE N'%Excel%' OR m.Name LIKE N'%Spreadsheet%' OR m.Name LIKE N'%bảng tính%' THEN 2
    WHEN m.Name LIKE N'%PowerPoint%' OR m.Name LIKE N'%Presentation%' OR m.Name LIKE N'%trình chiếu%' THEN 3
    ELSE 1 END
FROM PracticalExercises pe
JOIN Topics t ON t.TopicId = pe.TopicId
JOIN Modules m ON m.ModuleId = t.ModuleId;");

            migrationBuilder.CreateTable(
                name: "PracticeSets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticeSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PracticeSets_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PracticeAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PracticeSetId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    OpenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SolutionMode = table.Column<int>(type: "int", nullable: false),
                    SolutionOpenAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssignedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticeAssignments", x => x.Id);
                    table.CheckConstraint("CK_PracticeAssignments_Due", "[DueAt] IS NULL OR [DueAt] > [OpenAt]");
                    table.CheckConstraint("CK_PracticeAssignments_SolutionDate", "[SolutionMode] <> 3 OR [SolutionOpenAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_PracticeAssignments_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PracticeAssignments_PracticeSets_PracticeSetId",
                        column: x => x.PracticeSetId,
                        principalTable: "PracticeSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PracticeSetItems",
                columns: table => new
                {
                    PracticeSetId = table.Column<int>(type: "int", nullable: false),
                    PracticalExerciseId = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PracticeSetItems", x => new { x.PracticeSetId, x.PracticalExerciseId });
                    table.ForeignKey(
                        name: "FK_PracticeSetItems_PracticalExercises_PracticalExerciseId",
                        column: x => x.PracticalExerciseId,
                        principalTable: "PracticalExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PracticeSetItems_PracticeSets_PracticeSetId",
                        column: x => x.PracticeSetId,
                        principalTable: "PracticeSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PracticalExercises_OfficeApp_TopicId",
                table: "PracticalExercises",
                columns: new[] { "OfficeApp", "TopicId" });

            migrationBuilder.CreateIndex(
                name: "IX_PracticeAssignments_ClassId",
                table: "PracticeAssignments",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticeAssignments_PracticeSetId_ClassId",
                table: "PracticeAssignments",
                columns: new[] { "PracticeSetId", "ClassId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PracticeSetItems_PracticalExerciseId",
                table: "PracticeSetItems",
                column: "PracticalExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_PracticeSets_CreatedById_CreatedAt",
                table: "PracticeSets",
                columns: new[] { "CreatedById", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PracticeAssignments");

            migrationBuilder.DropTable(
                name: "PracticeSetItems");

            migrationBuilder.DropTable(
                name: "PracticeSets");

            migrationBuilder.DropIndex(
                name: "IX_PracticalExercises_OfficeApp_TopicId",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "OfficeApp",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "SolutionNote",
                table: "PracticalExercises");
        }
    }
}
