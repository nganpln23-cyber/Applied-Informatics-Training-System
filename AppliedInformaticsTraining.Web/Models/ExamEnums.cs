namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Lifecycle of one exam attempt. Owner: Member 3.</summary>
public enum ExamAttemptStatus
{
    /// <summary>The learner is taking the exam. Only one per learner and exam (filtered unique index).</summary>
    InProgress = 1,
    /// <summary>The learner submitted before the time ran out.</summary>
    Submitted = 2,
    /// <summary>The server submitted the attempt because the time ran out.</summary>
    AutoSubmitted = 3
}
