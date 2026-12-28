namespace BuildingBlocks.Application.Common.Email;

/// <summary>Builds absolute frontend URLs included in transactional emails.</summary>
public interface IEmailLinkBuilder
{
    string BuildAcceptInvitationUrl(string token);
    string BuildLoginUrl();
}
