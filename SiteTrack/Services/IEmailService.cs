namespace SiteTrack.Services;

/// <summary>
/// Strongly-typed SMTP configuration bound from the "Smtp" configuration section.
/// </summary>
public class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromName { get; set; } = "SiteTrack Construction Manager";
    public string FromEmail { get; set; } = string.Empty;
}

public record EmailSendResult(bool Success, string? ErrorMessage = null);

public interface IEmailService
{
    Task<EmailSendResult> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}
