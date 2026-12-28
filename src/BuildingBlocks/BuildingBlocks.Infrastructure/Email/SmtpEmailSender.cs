using BuildingBlocks.Application.Common.Email;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;

namespace BuildingBlocks.Infrastructure.Email;

/// <summary>Sends email messages via SMTP using MailKit.</summary>
public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Email sending is disabled. Skipped message to '{Recipient}' with subject '{Subject}'.",
                message.To,
                message.Subject
            );
            return;
        }

        using var mimeMessage = BuildMimeMessage(_options, message);
        var fromDomain = mimeMessage.From.Mailboxes.FirstOrDefault()?.Domain;
        using var client = new SmtpClient
        {
            Timeout = _options.Smtp.TimeoutSeconds * 1000,
            CheckCertificateRevocation = _options.Smtp.CheckCertificateRevocation
        };

        if (!string.IsNullOrWhiteSpace(fromDomain))
        {
            client.LocalDomain = fromDomain;
        }

        var socketOptions = MapSecurity(_options.Smtp.Security);
        await client.ConnectAsync(_options.Smtp.Host, _options.Smtp.Port, socketOptions, cancellationToken);

        try
        {
            if (!string.IsNullOrWhiteSpace(_options.Smtp.Username))
            {
                await client.AuthenticateAsync(_options.Smtp.Username, _options.Smtp.Password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(mimeMessage, cancellationToken);
            _logger.LogInformation("Sent email to '{Recipient}' with subject '{Subject}'.", message.To, message.Subject);
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(quit: true, cancellationToken);
            }
        }
    }

    public static MimeMessage BuildMimeMessage(EmailOptions options, EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(message);

        var mime = new MimeMessage();
        var fromMailbox = new MailboxAddress(options.FromName, options.FromAddress);
        mime.From.Add(fromMailbox);
        if (!string.IsNullOrWhiteSpace(fromMailbox.Domain))
        {
            mime.MessageId = MimeUtils.GenerateMessageId(fromMailbox.Domain);
        }
        mime.To.Add(MailboxAddress.Parse(message.To));

        if (message.Cc is not null)
        {
            foreach (var cc in message.Cc.Where(address => !string.IsNullOrWhiteSpace(address)))
            {
                mime.Cc.Add(MailboxAddress.Parse(cc));
            }
        }

        if (message.Bcc is not null)
        {
            foreach (var bcc in message.Bcc.Where(address => !string.IsNullOrWhiteSpace(address)))
            {
                mime.Bcc.Add(MailboxAddress.Parse(bcc));
            }
        }

        if (!string.IsNullOrWhiteSpace(message.ReplyTo))
        {
            mime.ReplyTo.Add(MailboxAddress.Parse(message.ReplyTo));
        }

        mime.Subject = message.Subject;

        var builder = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody };

        if (message.Attachments is not null)
        {
            foreach (var attachment in message.Attachments)
            {
                var contentType = ContentType.Parse(attachment.ContentType);
                builder.Attachments.Add(attachment.FileName, attachment.Content, contentType);
            }
        }

        mime.Body = builder.ToMessageBody();
        return mime;
    }

    private static SecureSocketOptions MapSecurity(SmtpSecurityMode mode) =>
        mode switch
        {
            SmtpSecurityMode.None => SecureSocketOptions.None,
            SmtpSecurityMode.Auto => SecureSocketOptions.Auto,
            SmtpSecurityMode.StartTls => SecureSocketOptions.StartTls,
            SmtpSecurityMode.SslOnConnect => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.StartTls
        };
}
