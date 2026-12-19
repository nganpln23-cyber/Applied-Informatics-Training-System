using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOnlineSubmissionContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                table: "PracticalSubmissions",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "FilePath",
                table: "PracticalSubmissions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<string>(
                name: "OnlineContent",
                table: "PracticalSubmissions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OnlineTextLength",
                table: "PracticalSubmissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions",
                sql: "[FilePath] IS NOT NULL OR [OnlineContent] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PracticalSubmissions_HasAnswer",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "OnlineContent",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "OnlineTextLength",
                table: "PracticalSubmissions");

            migrationBuilder.AlterColumn<string>(
                name: "OriginalFileName",
                table: "PracticalSubmissions",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FilePath",
                table: "PracticalSubmissions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
