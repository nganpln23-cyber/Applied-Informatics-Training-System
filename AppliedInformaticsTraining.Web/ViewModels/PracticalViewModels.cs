using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.ViewModels
{
    public class PracticalExerciseFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên bài.")]
        [StringLength(200, ErrorMessage = "Tên bài không được quá 200 ký tự.")]
        [Display(Name = "Tên bài")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập hướng dẫn và yêu cầu.")]
        [Display(Name = "Hướng dẫn & yêu cầu")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn chủ đề.")]
        [Display(Name = "Chủ đề")]
        public int TopicId { get; set; }

        [Display(Name = "Ứng dụng")]
        public Models.OfficeApp OfficeApp { get; set; } = Models.OfficeApp.Word;

        [StringLength(4000, ErrorMessage = "Đáp án tham khảo tối đa 4000 ký tự.")]
        [Display(Name = "Đáp án tham khảo (các bước giải)")]
        public string? SolutionNote { get; set; }

        [Range(1, 100, ErrorMessage = "Điểm tối đa phải từ 1 đến 100.")]
        [Display(Name = "Điểm tối đa")]
        public decimal MaxScore { get; set; } = 10m;

        [Range(1, 600, ErrorMessage = "Thời gian làm bài phải từ 1 đến 600 phút.")]
        [Display(Name = "Thời gian làm bài (phút)")]
        public int? TimeLimitMinutes { get; set; }

        [Display(Name = "File đề bài (.docx, .xlsx, .pptx, .pdf, .zip)")]
        public IFormFile? StarterFile { get; set; }

        [Display(Name = "File bài giải mẫu (.docx, .xlsx, .pptx, .pdf, .zip)")]
        public IFormFile? SampleResultFile { get; set; }

        public string? ExistingStarterFileName { get; set; }
        public string? ExistingStarterFilePath { get; set; }
        public string? ExistingSampleResultFileName { get; set; }
        public string? ExistingSampleResultFilePath { get; set; }

        /// <summary>Starting data of the online spreadsheet (Excel exercises), JSON {"cells":[[...]]}.</summary>
        public string? SheetTemplate { get; set; }

        public List<ChecklistItemInput> Checklists { get; set; } = new();
    }

    public class ChecklistItemInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mô tả tiêu chí.")]
        [StringLength(300)]
        public string Criterion { get; set; } = string.Empty;

        [Range(0.1, 100, ErrorMessage = "Điểm phải lớn hơn 0.")]
        public decimal Points { get; set; } = 1m;

        /// <summary>Rule checked on the submitted file (optional, see OfficeRules); its parameter is ExpectedValue.</summary>
        [StringLength(40)]
        public string? CheckRule { get; set; }

        /// <summary>Excel auto check (optional): cell, expected formula (alternatives with "||"), expected value.</summary>
        [StringLength(60)]
        public string? CheckCell { get; set; }

        [StringLength(500)]
        public string? ExpectedFormula { get; set; }

        [StringLength(200)]
        public string? ExpectedValue { get; set; }
    }

    public class GradeSubmissionViewModel
    {
        public int SubmissionId { get; set; }
        public int PracticalExerciseId { get; set; }
        public string ExerciseTitle { get; set; } = string.Empty;
        public string LearnerName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public string? SubmittedFileName { get; set; }

        /// <summary>Online answer (Quill Delta JSON), loaded from the database; never posted back.</summary>
        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public string? OnlineContent { get; set; }

        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public bool HasSheet { get; set; }

        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public string? SheetContent { get; set; }

        /// <summary>Automatic check of the Excel answer (uploaded .xlsx or online sheet), computed when the page is shown.</summary>
        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public IReadOnlyList<Helpers.AutoCheckResult> AutoChecks { get; set; } = [];

        [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
        public string? AutoCheckError { get; set; }
        public string SubmittedFilePath { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }

        [Display(Name = "Nhận xét của giảng viên")]
        public string? InstructorFeedback { get; set; }

        public List<ChecklistGradeInput> ChecklistScores { get; set; } = new();
    }

    public class ChecklistGradeInput
    {
        public int ChecklistId { get; set; }
        public string Criterion { get; set; } = string.Empty;
        public decimal MaxPoints { get; set; }
        public decimal AwardedPoints { get; set; }
        public string? Note { get; set; }
    }
}