using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

public class AnswerOption
{
    public int OptionId { get; set; }

    public int QuestionId { get; set; }

    public Question? Question { get; set; }

    [Required, StringLength(1000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; } = false;

    public int DisplayOrder { get; set; } = 1;
}