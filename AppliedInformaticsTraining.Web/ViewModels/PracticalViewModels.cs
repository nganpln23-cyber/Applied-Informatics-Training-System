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

        [Range(1, 100, ErrorMessage = "Điểm tối đa phải từ 1 đến 100.")]
        [Display(Name = "Điểm tối đa")]
        public decimal MaxScore { get; set; } = 10m;

        [Display(Name = "File đề bài (.docx, .xlsx, .pptx, .pdf, .zip)")]
        public IFormFile? StarterFile { get; set; }

        [Display(Name = "File bài giải mẫu (.docx, .xlsx, .pptx, .pdf, .zip)")]
        public IFormFile? SampleResultFile { get; set; }

        public string? ExistingStarterFileName { get; set; }
        public string? ExistingStarterFilePath { get; set; }
        public string? ExistingSampleResultFileName { get; set; }
        public string? ExistingSampleResultFilePath { get; set; }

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
    }

    public class GradeSubmissionViewModel
    {
        public int SubmissionId { get; set; }
        public int PracticalExerciseId { get; set; }
        public string ExerciseTitle { get; set; } = string.Empty;
        public string LearnerName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public string SubmittedFileName { get; set; } = string.Empty;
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