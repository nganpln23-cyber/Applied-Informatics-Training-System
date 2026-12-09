namespace AppliedInformaticsTraining.Web.Models;

/// <summary>Security / administration audit trail (login attempts, user changes, content changes).</summary>
public class AuditLog
{
    public long Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? UserId { get; set; }

    public string? UserName { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? Target { get; set; }

    public string? Details { get; set; }

    public string? IpAddress { get; set; }
}