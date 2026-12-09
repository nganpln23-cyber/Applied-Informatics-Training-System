using AppliedInformaticsTraining.Web.Services.Interfaces;

namespace AppliedInformaticsTraining.Web.Middleware;

/// <summary>
/// Last line of defence: any exception that no controller or service handled is logged with an error id,
/// written to the audit trail, and the user sees a friendly error page showing that id.
/// In Development the exception is re-thrown so the developer exception page still appears.
/// </summary>
public class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client closed the connection: nothing to report.
        }
        catch (Exception ex)
        {
            var errorId = context.TraceIdentifier;
            logger.LogError(ex, "Unhandled exception {ErrorId} on {Method} {Path}",
                errorId, context.Request.Method, context.Request.Path);

            if (environment.IsDevelopment() || context.Response.HasStarted)
            {
                throw;
            }

            await TryAuditAsync(context, ex, errorId);

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            var wantsJson = context.Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
            if (wantsJson)
            {
                await context.Response.WriteAsJsonAsync(new { error = "Unexpected error", errorId });
            }
            else
            {
                context.Response.Redirect($"/Home/Error?id={Uri.EscapeDataString(errorId)}");
            }
        }
    }

    private async Task TryAuditAsync(HttpContext context, Exception ex, string errorId)
    {
        try
        {
            var audit = context.RequestServices.GetService<IAuditService>();
            if (audit is not null)
            {
                await audit.LogAsync("Unhandled error", context.Request.Path, $"{ex.GetType().Name} (id {errorId})");
            }
        }
        catch (Exception auditEx)
        {
            logger.LogError(auditEx, "Could not record unhandled error {ErrorId} in the audit log.", errorId);
        }
    }
}