using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppliedInformaticsTraining.Web.Models;

public class GradingChecklist
{
    public int Id { get; set; }

    public int PracticalExerciseId { get; set; }
    public PracticalExercise PracticalExercise { get; set; } = null!;

    [Required, StringLength(300)]
    public string Criterion { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    public decimal Points { get; set; }

    public int OrderIndex { get; set; }
}