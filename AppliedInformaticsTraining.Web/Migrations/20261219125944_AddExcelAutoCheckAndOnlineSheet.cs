using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddExcelAutoCheckAndOnlineSheet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions");

            migrationBuilder.AddColumn<string>(
                name: "SheetContent",
                table: "PracticalSubmissions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SheetTemplate",
                table: "PracticalExercises",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CheckCell",
                table: "GradingChecklists",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpectedFormula",
                table: "GradingChecklists",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpectedValue",
                table: "GradingChecklists",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions",
                sql: "[FilePath] IS NOT NULL OR [OnlineContent] IS NOT NULL OR [SheetContent] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "SheetContent",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "SheetTemplate",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "CheckCell",
                table: "GradingChecklists");

            migrationBuilder.DropColumn(
                name: "ExpectedFormula",
                table: "GradingChecklists");

            migrationBuilder.DropColumn(
                name: "ExpectedValue",
                table: "GradingChecklists");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions",
                sql: "[FilePath] IS NOT NULL OR [OnlineContent] IS NOT NULL");
        }
    }
}
