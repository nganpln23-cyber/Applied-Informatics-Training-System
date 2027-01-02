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

    // ---- Automatic check of an Excel answer (Helpers/ExcelChecker.cs, ClosedXML). All optional. ----

    /// <summary>Rule checked on the submitted .docx / .pptx / .xlsx file (A03, see OfficeExams/OfficeRules.cs); its parameter is ExpectedValue.</summary>
    [StringLength(40)]
    public string? CheckRule { get; set; }

    /// <summary>Cell to check, e.g. "E2" or "Sheet1!E2". Empty = criterion graded by hand only.</summary>
    [StringLength(60)]
    public string? CheckCell { get; set; }

    /// <summary>Expected formula, e.g. "=SUM(B2:D2)". Several accepted forms separated by "||". Compared ignoring case, spaces, $ and ; vs ,.</summary>
    [StringLength(500)]
    public string? ExpectedFormula { get; set; }

    /// <summary>Expected computed value (number compared with a small tolerance, text ignoring case).</summary>
    [StringLength(200)]
    public string? ExpectedValue { get; set; }
}