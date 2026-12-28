using BuildingBlocks.Application.Common.Email;

namespace BuildingBlocks.Infrastructure.Email;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public SmtpSecurityMode Security { get; set; } = SmtpSecurityMode.StartTls;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int TimeoutSeconds { get; set; } = 30;
}
