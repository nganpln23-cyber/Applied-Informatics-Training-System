using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AppliedInformaticsTraining.Web.Helpers;

public record OperationError(string Field, string Message);

/// <summary>Result returned by service methods so controllers can show validation messages.</summary>
public class OperationResult
{
    private OperationResult(IReadOnlyList<OperationError> errors) => Errors = errors;

    public IReadOnlyList<OperationError> Errors { get; }
    public bool Succeeded => Errors.Count == 0;

    public static OperationResult Ok() => new(Array.Empty<OperationError>());

    public static OperationResult Fail(string message) => new([new OperationError(string.Empty, message)]);

    public static OperationResult Fail(string field, string message) => new([new OperationError(field, message)]);

    /// <summary>Maps ASP.NET Core Identity errors onto the matching form fields.</summary>
    public static OperationResult FromIdentity(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return Ok();
        }

        var errors = result.Errors.Select(e =>
        {
            var field = e.Code switch
            {
                var c when c.Contains("UserName", StringComparison.OrdinalIgnoreCase) => "UserName",
                var c when c.Contains("Email", StringComparison.OrdinalIgnoreCase) => "Email",
                var c when c.Contains("Password", StringComparison.OrdinalIgnoreCase) => "Password",
                _ => string.Empty
            };
            return new OperationError(field, e.Description);
        }).ToList();

        return new OperationResult(errors);
    }
}

public static class OperationResultExtensions
{
    /// <summary>Copies the errors of a failed result into ModelState. Unknown fields become summary errors.</summary>
    public static void AddTo(this OperationResult result, ModelStateDictionary modelState, params string[] knownFields)
    {
        foreach (var error in result.Errors)
        {
            var key = knownFields.Contains(error.Field) ? error.Field : string.Empty;
            modelState.AddModelError(key, error.Message);
        }
    }
}