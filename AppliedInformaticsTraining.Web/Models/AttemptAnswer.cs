namespace AppliedInformaticsTraining.Web.Models;

/// <summary>
/// One option selected by the learner for one attempt question (many-to-many, so multiple-answer questions
/// are supported). The selected option always belongs to the same attempt question. Owner: Member 3.
/// </summary>
public class AttemptAnswer
{
    public int AttemptAnswerId { get; set; }

    public int AttemptQuestionId { get; set; }

    public AttemptQuestion? AttemptQuestion { get; set; }

    public int AttemptQuestionOptionId { get; set; }

    public AttemptQuestionOption? Option { get; set; }

    public DateTime SelectedAt { get; set; } = DateTime.UtcNow;
}
