namespace BuildingBlocks.Application.Common.Email;

/// <summary>Transport security mode for SMTP connections.</summary>
public enum SmtpSecurityMode
{
    None = 0,
    Auto = 1,
    StartTls = 2,
    SslOnConnect = 3
}
