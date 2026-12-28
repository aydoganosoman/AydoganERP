namespace BuildingBlocks.Application.Common.Email;

/// <summary>Represents an email message ready to be sent via <see cref="IEmailSender"/>.</summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    IReadOnlyList<string>? Cc = null,
    IReadOnlyList<string>? Bcc = null,
    string? ReplyTo = null,
    IReadOnlyList<EmailAttachment>? Attachments = null);
