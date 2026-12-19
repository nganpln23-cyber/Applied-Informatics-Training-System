using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppliedInformaticsTraining.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddExamApprovalWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_QuestionCount",
                table: "Exams");

            migrationBuilder.AddColumn<string>(
                name: "AssignedById",
                table: "Exams",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToId",
                table: "Exams",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignmentNote",
                table: "Exams",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentName",
                table: "Exams",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentPath",
                table: "Exams",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueDate",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PublishedAt",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublishedById",
                table: "Exams",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "Exams",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedById",
                table: "Exams",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewerId",
                table: "Exams",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SelectionMode",
                table: "Exams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Exams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedAt",
                table: "Exams",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ExamClasses",
                columns: table => new
                {
                    ExamId = table.Column<int>(type: "int", nullable: false),
                    ClassId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AssignedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamClasses", x => new { x.ExamId, x.ClassId });
                    table.ForeignKey(
                        name: "FK_ExamClasses_Classes_ClassId",
                        column: x => x.ClassId,
                        principalTable: "Classes",
                        principalColumn: "ClassId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamClasses_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "ExamId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExamQuestions",
                columns: table => new
                {
                    ExamId = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamQuestions", x => new { x.ExamId, x.QuestionId });
                    table.ForeignKey(
                        name: "FK_ExamQuestions_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "ExamId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExamQuestions_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "QuestionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExamReviewHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<int>(type: "int", nullable: false),
                    ToStatus = table.Column<int>(type: "int", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TargetUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamReviewHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamReviewHistory_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamReviewHistory_AspNetUsers_TargetUserId",
                        column: x => x.TargetUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExamReviewHistory_Exams_ExamId",
                        column: x => x.ExamId,
                        principalTable: "Exams",
                        principalColumn: "ExamId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Exams_AssignedToId",
                table: "Exams",
                column: "AssignedToId");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_ReviewedById",
                table: "Exams",
                column: "ReviewedById");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_ReviewerId",
                table: "Exams",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_Exams_Status",
                table: "Exams",
                column: "Status");

            // Data: exams published before the approval workflow existed become "Đã phát hành", with a history row.
            migrationBuilder.Sql("UPDATE [Exams] SET [Status] = 4, [PublishedById] = [CreatedById], [PublishedAt] = COALESCE([UpdatedAt], [CreatedAt]) WHERE [IsPublished] = 1;");
            migrationBuilder.Sql("INSERT INTO [ExamReviewHistory] ([ExamId], [Action], [FromStatus], [ToStatus], [ActorId], [At], [Note]) " +
                "SELECT [ExamId], 7, 0, 4, [CreatedById], SYSUTCDATETIME(), N'Đã xuất bản trước khi có quy trình duyệt' FROM [Exams] WHERE [IsPublished] = 1;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_PublishedStatus",
                table: "Exams",
                sql: "[IsPublished] = 0 OR [Status] = 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_QuestionCount",
                table: "Exams",
                sql: "[QuestionCount] BETWEEN 0 AND 200");

            migrationBuilder.CreateIndex(
                name: "IX_ExamClasses_ClassId",
                table: "ExamClasses",
                column: "ClassId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamQuestions_QuestionId",
                table: "ExamQuestions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamReviewHistory_ActorId",
                table: "ExamReviewHistory",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamReviewHistory_ExamId_At",
                table: "ExamReviewHistory",
                columns: new[] { "ExamId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamReviewHistory_TargetUserId",
                table: "ExamReviewHistory",
                column: "TargetUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_AspNetUsers_AssignedToId",
                table: "Exams",
                column: "AssignedToId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_AspNetUsers_ReviewedById",
                table: "Exams",
                column: "ReviewedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Exams_AspNetUsers_ReviewerId",
                table: "Exams",
                column: "ReviewerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Exams_AspNetUsers_AssignedToId",
                table: "Exams");

            migrationBuilder.DropForeignKey(
                name: "FK_Exams_AspNetUsers_ReviewedById",
                table: "Exams");

            migrationBuilder.DropForeignKey(
                name: "FK_Exams_AspNetUsers_ReviewerId",
                table: "Exams");

            migrationBuilder.DropTable(
                name: "ExamClasses");

            migrationBuilder.DropTable(
                name: "ExamQuestions");

            migrationBuilder.DropTable(
                name: "ExamReviewHistory");

            migrationBuilder.DropIndex(
                name: "IX_Exams_AssignedToId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_ReviewedById",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_ReviewerId",
                table: "Exams");

            migrationBuilder.DropIndex(
                name: "IX_Exams_Status",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_PublishedStatus",
                table: "Exams");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_QuestionCount",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AssignedById",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AssignedToId",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AssignmentNote",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AttachmentName",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "AttachmentPath",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "DueDate",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "PublishedById",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ReviewedById",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "ReviewerId",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "SelectionMode",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Exams");

            migrationBuilder.DropColumn(
                name: "SubmittedAt",
                table: "Exams");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_QuestionCount",
                table: "Exams",
                sql: "[QuestionCount] BETWEEN 1 AND 200");
        }
    }
}
