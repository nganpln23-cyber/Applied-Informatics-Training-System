using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

public enum QuestionDifficulty
{
    [Display(Name = "Dễ")] Easy = 1,
    [Display(Name = "Trung bình")] Medium = 2,
    [Display(Name = "Khó")] Hard = 3
}

public enum QuestionType
{
    [Display(Name = "Một đáp án")] SingleChoice = 1,
    [Display(Name = "Nhiều đáp án")] MultipleChoice = 2
}