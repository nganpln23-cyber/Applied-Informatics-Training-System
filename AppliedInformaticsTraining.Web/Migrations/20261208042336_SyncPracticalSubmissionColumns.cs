using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class SyncPracticalSubmissionColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExamAttemptId",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "FileSizeBytes",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "InstructorComment",
                table: "PracticalSubmissions");

            migrationBuilder.DropColumn(
                name: "TimeLimitMinutes",
                table: "PracticalExercises");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "GradingChecklists");

            migrationBuilder.RenameColumn(
                name: "SubmittedFileUrl",
                table: "PracticalSubmissions",
                newName: "FilePath");

            migrationBuilder.RenameColumn(
                name: "StarterFileUrl",
                table: "PracticalExercises",
                newName: "StarterFilePath");

            migrationBuilder.RenameColumn(
                name: "SampleResultUrl",
                table: "PracticalExercises",
                newName: "SampleResultFilePath");

            migrationBuilder.RenameColumn(
                name: "SampleResultName",
                table: "PracticalExercises",
                newName: "SampleResultFileName");

            migrationBuilder.RenameColumn(
                name: "MaxPoints",
                table: "GradingChecklists",
                newName: "Points");

            migrationBuilder.RenameColumn(
                name: "CriterionName",
                table: "GradingChecklists",
                newName: "Criterion");

            migrationBuilder.AlterColumn<string>(
                name: "LearnerId",
                table: "PracticalSubmissions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "GradedById",
                table: "PracticalSubmissions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstructorFeedback",
                table: "PracticalSubmissions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedById",
                table: "PracticalExercises",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InstructorFeedback",
                table: "PracticalSubmissions");

            migrationBuilder.RenameColumn(
                name: "FilePath",
                table: "PracticalSubmissions",
                newName: "SubmittedFileUrl");

            migrationBuilder.RenameColumn(
                name: "StarterFilePath",
                table: "PracticalExercises",
                newName: "StarterFileUrl");

            migrationBuilder.RenameColumn(
                name: "SampleResultFilePath",
                table: "PracticalExercises",
                newName: "SampleResultUrl");

            migrationBuilder.RenameColumn(
                name: "SampleResultFileName",
                table: "PracticalExercises",
                newName: "SampleResultName");

            migrationBuilder.RenameColumn(
                name: "Points",
                table: "GradingChecklists",
                newName: "MaxPoints");

            migrationBuilder.RenameColumn(
                name: "Criterion",
                table: "GradingChecklists",
                newName: "CriterionName");

            migrationBuilder.AlterColumn<string>(
                name: "LearnerId",
                table: "PracticalSubmissions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AlterColumn<string>(
                name: "GradedById",
                table: "PracticalSubmissions",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExamAttemptId",
                table: "PracticalSubmissions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FileSizeBytes",
                table: "PracticalSubmissions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "InstructorComment",
                table: "PracticalSubmissions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedById",
                table: "PracticalExercises",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AddColumn<int>(
                name: "TimeLimitMinutes",
                table: "PracticalExercises",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "GradingChecklists",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }
    }
}
