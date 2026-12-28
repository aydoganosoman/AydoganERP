using BuildingBlocks.Application.Common.Email;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure.Email;

public sealed class EmailLinkBuilder : IEmailLinkBuilder
{
    private readonly string _baseUrl;

    public EmailLinkBuilder(IOptions<EmailOptions> options)
    {
        _baseUrl = options.Value.FrontendBaseUrl.Trim().TrimEnd('/');
    }

    public string BuildAcceptInvitationUrl(string token) =>
        $"{_baseUrl}/auth/accept-invitation?token={Uri.EscapeDataString(token)}";

    public string BuildLoginUrl() => $"{_baseUrl}/auth/login";
}
