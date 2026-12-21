using AppliedInformaticsTraining.Web.Services.Interfaces;

namespace AppliedInformaticsTraining.Web.Services.Implementations;

public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IAppEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody)
    {
        logger.LogInformation("E-mail (not actually sent) to {To} | {Subject} | {Body}", to, subject, htmlBody);
        return Task.CompletedTask;
    }
}