namespace BuildingBlocks.Application.Common.Email;

/// <summary>Sends outbound email messages through the configured transport.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
