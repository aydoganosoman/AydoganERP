using MimeKit;

namespace BuildingBlocks.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; }
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
    public string AcceptInvitationPath { get; set; } = "/auth/accept-invitation";
    public string LoginPath { get; set; } = "/auth/login";
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "AydoganERP";
    public SmtpOptions Smtp { get; set; } = new();

    public void Validate()
    {
        if (
            string.IsNullOrWhiteSpace(FrontendBaseUrl)
            || !Uri.TryCreate(FrontendBaseUrl, UriKind.Absolute, out var frontendUri)
            || (frontendUri.Scheme != Uri.UriSchemeHttp && frontendUri.Scheme != Uri.UriSchemeHttps)
        )
        {
            throw new InvalidOperationException("Email:FrontendBaseUrl must be a valid absolute http or https URL.");
        }

        if (!Enabled)
        {
            return;
        }

        if (
            string.IsNullOrWhiteSpace(FromAddress)
            || !MailboxAddress.TryParse(FromAddress, out var fromMailbox)
            || !IsValidMailboxAddress(fromMailbox.Address)
        )
        {
            throw new InvalidOperationException("Email:FromAddress must be a valid email address when Email:Enabled is true.");
        }

        if (string.IsNullOrWhiteSpace(Smtp.Host))
        {
            throw new InvalidOperationException("Email:Smtp:Host must be configured when Email:Enabled is true.");
        }

        if (Smtp.Port is < 1 or > 65535)
        {
            throw new InvalidOperationException("Email:Smtp:Port must be between 1 and 65535.");
        }

        if (Smtp.TimeoutSeconds is < 1 or > 300)
        {
            throw new InvalidOperationException("Email:Smtp:TimeoutSeconds must be between 1 and 300.");
        }

        if (!Enum.IsDefined(Smtp.Security))
        {
            throw new InvalidOperationException("Email:Smtp:Security must be a valid SmtpSecurityMode value.");
        }
    }

    private static bool IsValidMailboxAddress(string address)
    {
        var atIndex = address.IndexOf('@');
        return atIndex > 0 && atIndex < address.Length - 1 && address.IndexOf('@', atIndex + 1) == -1;
    }
}
