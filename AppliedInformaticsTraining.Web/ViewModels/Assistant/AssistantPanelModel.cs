namespace AppliedInformaticsTraining.Web.ViewModels.Assistant;

/// <summary>Model of the reusable AI help panel. Member 3 can drop the partial into practice/review pages.</summary>
public record AssistantPanelModel(int QuestionId, bool AllowHint, bool AllowExplain, IReadOnlyCollection<int>? SelectedOptionIds = null);
