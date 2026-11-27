using System.Net;
using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace SiteTrack.Services;

/// <summary>
/// Sends real emails via SMTP (configured for Gmail STARTTLS on port 587) using IPv4-first Socket connect
/// while preserving the SMTP hostname for strict TLS certificate validation.
/// </summary>
public class MailKitEmailService : IEmailService
{
    private readonly SmtpOptions _options;
    private readonly ILogger<MailKitEmailService> _logger;

    public MailKitEmailService(IOptions<SmtpOptions> options, ILogger<MailKitEmailService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(toEmail))
        {
            return new EmailSendResult(false, "Recipient email address is required.");
        }

        if (string.IsNullOrWhiteSpace(_options.Host) ||
            string.IsNullOrWhiteSpace(_options.Username) ||
            string.IsNullOrWhiteSpace(_options.Password))
        {
            const string msg = "SMTP credentials are not configured. Set Smtp:Username and Smtp:Password in appsettings.Development.json or environment variables.";
            _logger.LogWarning(msg);
            return new EmailSendResult(false, msg);
        }

        var fromAddress = string.IsNullOrWhiteSpace(_options.FromEmail) ? _options.Username : _options.FromEmail;

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_options.FromName, fromAddress));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var client = new SmtpClient { Timeout = 15000 };
            var secureOption = _options.Port == 465
                ? SecureSocketOptions.SslOnConnect
                : (_options.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto);

            // Connect via IPv4 socket to avoid Docker IPv6 timeouts, while keeping _options.Host for SSL cert check.
            var ipv4Address = await ResolveIPv4AddressAsync(_options.Host, cancellationToken);
            if (ipv4Address != null)
            {
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    await socket.ConnectAsync(ipv4Address, _options.Port, cancellationToken);
                    await client.ConnectAsync(socket, _options.Host, _options.Port, secureOption, cancellationToken);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }
            else
            {
                await client.ConnectAsync(_options.Host, _options.Port, secureOption, cancellationToken);
            }

            await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
            var sendRequest = new SmtpSendRequest(message);
            await client.SendAsync(FormatOptions.Default, sendRequest, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            return new EmailSendResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMTP email to {Recipient}", toEmail);
            return new EmailSendResult(false, ex.Message);
        }
    }

    private static async Task<IPAddress?> ResolveIPv4AddressAsync(string host, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(host, out var parsed))
        {
            return parsed.AddressFamily == AddressFamily.InterNetwork ? parsed : null;
        }

        try
        {
            var ipv4 = await Dns.GetHostAddressesAsync(host, AddressFamily.InterNetwork, cancellationToken);
            return ipv4.FirstOrDefault();
        }
        catch
        {
            return null;
        }
    }
}
