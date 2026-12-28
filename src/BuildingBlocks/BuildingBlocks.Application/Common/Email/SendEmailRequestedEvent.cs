namespace BuildingBlocks.Application.Common.Email;

/// <summary>
/// Outbox integration event requesting asynchronous email delivery.
/// When <see cref="IsBodyProtected"/> is true, <see cref="HtmlBody"/> and <see cref="TextBody"/>
/// are encrypted via <c>ISecretProtector</c> so sensitive links or tokens are never stored in plain text.
/// </summary>
public sealed record SendEmailRequestedEvent(
    string To,
    string Subject,
    string HtmlBody,
    string? TextBody = null,
    IReadOnlyList<string>? Cc = null,
    IReadOnlyList<string>? Bcc = null,
    string? ReplyTo = null,
    bool IsBodyProtected = false)
{
    public const string BodyProtectionPurpose = "email-outbox-body";
}
