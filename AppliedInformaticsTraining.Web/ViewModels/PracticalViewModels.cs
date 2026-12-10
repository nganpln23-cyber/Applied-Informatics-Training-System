using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace AppliedInformaticsTraining.Web.ViewModels
{
    public class PracticalExerciseFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Exercise title is required.")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
        [Display(Name = "Exercise Title")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Instructions and requirements are required.")]
        [Display(Name = "Instructions & Requirements")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Topic ID is required.")]
        [Display(Name = "Topic ID")]
        public int TopicId { get; set; }

        [Range(1, 100, ErrorMessage = "Max score must be between 1 and 100.")]
        [Display(Name = "Max Score")]
        public decimal MaxScore { get; set; } = 10m;

        [Display(Name = "Starter File (.docx, .xlsx, .pptx, .pdf, .zip)")]
        public IFormFile? StarterFile { get; set; }

        [Display(Name = "Sample Solution File (.docx, .xlsx, .pptx, .pdf, .zip)")]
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

        [Required(ErrorMessage = "Criterion description is required.")]
        [StringLength(300)]
        public string Criterion { get; set; } = string.Empty;

        [Range(0.1, 100, ErrorMessage = "Points must be greater than 0.")]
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

        [Display(Name = "Instructor Feedback")]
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