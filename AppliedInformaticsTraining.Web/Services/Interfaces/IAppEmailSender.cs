namespace AppliedInformaticsTraining.Web.Services.Interfaces;

/// <summary>
/// Sends e-mail (password reset). The default implementation only writes to the log, so no SMTP server is needed
/// for the course project. Replace the registration in Program.cs with an SMTP implementation if required.
/// </summary>
public interface IAppEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody);
}