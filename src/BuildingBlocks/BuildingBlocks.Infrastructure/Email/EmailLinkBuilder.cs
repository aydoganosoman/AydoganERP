using BuildingBlocks.Application.Common.Email;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure.Email;

public sealed class EmailLinkBuilder : IEmailLinkBuilder
{
    private readonly string _baseUrl;
    private readonly string _acceptInvitationPath;
    private readonly string _loginPath;

    public EmailLinkBuilder(IOptions<EmailOptions> options)
    {
        var value = options.Value;
        _baseUrl = value.FrontendBaseUrl.Trim().TrimEnd('/');
        _acceptInvitationPath = NormalizePath(value.AcceptInvitationPath, "/auth/accept-invitation");
        _loginPath = NormalizePath(value.LoginPath, "/auth/login");
    }

    public string BuildAcceptInvitationUrl(string token) =>
        $"{_baseUrl}{_acceptInvitationPath}?token={Uri.EscapeDataString(token)}";

    public string BuildLoginUrl() => $"{_baseUrl}{_loginPath}";

    private static string NormalizePath(string? path, string fallback)
    {
        var trimmed = string.IsNullOrWhiteSpace(path) ? fallback : path.Trim();
        return "/" + trimmed.Trim('/');
    }
}
