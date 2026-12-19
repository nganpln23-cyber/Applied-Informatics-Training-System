namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Model of the shared "Quay lại / Tiếp theo" bar (Views/Shared/_NavButtons.cshtml). Same position and style on every
/// page: "Quay lại" (arrow left) on the left, "Tiếp theo" (arrow right) on the right, icon + text + tooltip.
/// Leave a URL empty to hide that button. Set <see cref="WarnUnsaved"/> on pages with a form or a running exam:
/// the back button then asks before leaving when there are unsaved changes (see wwwroot/js/site.js).
/// </summary>
public record NavButtonsModel(
    string? BackUrl,
    string BackText = "Quay lại",
    string? NextUrl = null,
    string NextText = "Tiếp theo",
    bool WarnUnsaved = false);
