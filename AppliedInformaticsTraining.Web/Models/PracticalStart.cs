namespace AppliedInformaticsTraining.Web.Models;

/// <summary>The moment a learner started an exercise that has a time limit. The server computes the deadline from it.</summary>
public class PracticalStart
{
    public int Id { get; set; }

    public int PracticalExerciseId { get; set; }

    public PracticalExercise? PracticalExercise { get; set; }

    public string LearnerId { get; set; } = string.Empty;

    public ApplicationUser? Learner { get; set; }

    public DateTime StartedAt { get; set; }
}
