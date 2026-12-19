using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AppliedInformaticsTraining.Web.Helpers;

/// <summary>
/// Binds decimal / double / float form values written either with a dot ("2.5", what an &lt;input type="number"&gt;
/// always sends) or with the Vietnamese decimal comma ("2,5"). Without it, on a server whose culture is vi-VN the
/// dot is read as a thousands separator and "2.5" is rejected or misread. Display formatting is not changed.
/// </summary>
public class FlexibleDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (result == ValueProviderResult.None) return Task.CompletedTask;

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);
        var text = result.FirstValue?.Trim();
        var type = Nullable.GetUnderlyingType(bindingContext.ModelType) ?? bindingContext.ModelType;

        if (string.IsNullOrEmpty(text))
        {
            // Empty: null for nullable types; the [Required] / implicit required check reports it otherwise.
            if (Nullable.GetUnderlyingType(bindingContext.ModelType) is not null)
                bindingContext.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        // A dot is always the decimal separator (invariant); otherwise fall back to the request culture ("2,5").
        if (TryParse(text, type, CultureInfo.InvariantCulture, out var value)
            || TryParse(text, type, CultureInfo.CurrentCulture, out value))
        {
            bindingContext.Result = ModelBindingResult.Success(value);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName,
                bindingContext.ModelMetadata.ModelBindingMessageProvider.AttemptedValueIsInvalidAccessor(
                    text, bindingContext.ModelMetadata.DisplayName ?? bindingContext.ModelName));
        }
        return Task.CompletedTask;
    }

    private static bool TryParse(string text, Type type, CultureInfo culture, out object? value)
    {
        const NumberStyles styles = NumberStyles.Float; // no thousands separators: "1.5" never becomes 15
        value = null;
        if (type == typeof(decimal) && decimal.TryParse(text, styles, culture, out var d)) value = d;
        else if (type == typeof(double) && double.TryParse(text, styles, culture, out var db)) value = db;
        else if (type == typeof(float) && float.TryParse(text, styles, culture, out var f)) value = f;
        return value is not null;
    }
}

public class FlexibleDecimalModelBinderProvider : IModelBinderProvider
{
    private static readonly HashSet<Type> Types = [typeof(decimal), typeof(double), typeof(float)];

    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return Types.Contains(type) ? new FlexibleDecimalModelBinder() : null;
    }
}
