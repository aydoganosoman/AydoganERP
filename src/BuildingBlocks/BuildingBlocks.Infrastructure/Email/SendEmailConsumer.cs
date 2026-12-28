using BuildingBlocks.Application.Common.Email;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using MassTransit;

namespace BuildingBlocks.Infrastructure.Email;

/// <summary>
/// Asynchronously delivers outbox-queued emails with MassTransit retry resilience and inbox deduplication.
/// </summary>
public sealed class SendEmailConsumer : IConsumer<SendEmailRequestedEvent>
{
    private readonly IEmailSender _emailSender;
    private readonly ISecretProtector _secretProtector;
    private readonly IDefaultInboxDbContext _inboxDb;

    public SendEmailConsumer(
        IEmailSender emailSender,
        ISecretProtector secretProtector,
        IDefaultInboxDbContext inboxDb)
    {
        _emailSender = emailSender;
        _secretProtector = secretProtector;
        _inboxDb = inboxDb;
    }

    public Task Consume(ConsumeContext<SendEmailRequestedEvent> context)
    {
        var ev = context.Message;

        return _inboxDb.TryExecuteInboxAsync(
            context.MessageId,
            nameof(SendEmailConsumer),
            async ct =>
            {
                var htmlBody = ev.IsBodyProtected
                    ? _secretProtector.Unprotect(ev.HtmlBody, SendEmailRequestedEvent.BodyProtectionPurpose)
                    : ev.HtmlBody;
                var textBody = ev.TextBody is null
                    ? null
                    : ev.IsBodyProtected
                        ? _secretProtector.Unprotect(ev.TextBody, SendEmailRequestedEvent.BodyProtectionPurpose)
                        : ev.TextBody;

                var email = new EmailMessage(
                    ev.To,
                    ev.Subject,
                    htmlBody,
                    textBody,
                    ev.Cc,
                    ev.Bcc,
                    ev.ReplyTo);

                await _emailSender.SendAsync(email, ct);
            },
            context.CancellationToken);
    }
}
