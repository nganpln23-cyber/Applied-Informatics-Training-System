namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>Practice / exam settings ("Exam" section of appsettings.json). Owner: Member 3.</summary>
public class ExamOptions
{
    public const string SectionName = "Exam";

    /// <summary>Answers that arrive up to this many seconds after the deadline are still accepted (network delay).</summary>
    public int SubmitGraceSeconds { get; set; } = 30;

    /// <summary>How often the exam page saves changed answers in the background.</summary>
    public int AutoSaveSeconds { get; set; } = 15;

    /// <summary>How often the background job grades attempts whose time ran out while the learner was away.</summary>
    public int ExpiryCheckSeconds { get; set; } = 60;

    /// <summary>Default number of questions in one practice set.</summary>
    public int PracticeSetSize { get; set; } = 10;
}
