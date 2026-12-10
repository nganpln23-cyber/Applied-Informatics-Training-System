using System.ComponentModel.DataAnnotations;

namespace AppliedInformaticsTraining.Web.Models;

/// <summary>One row of the exam matrix: take <see cref="QuestionCount"/> published questions from a topic,
/// optionally of one difficulty (null = any difficulty). Owner: Member 3.</summary>
public class ExamTopicRule
{
    public int RuleId { get; set; }

    public int ExamId { get; set; }

    public Exam? Exam { get; set; }

    public int TopicId { get; set; }

    public Topic? Topic { get; set; }

    public QuestionDifficulty? Difficulty { get; set; }

    [Range(1, 200)]
    public int QuestionCount { get; set; } = 1;
}
