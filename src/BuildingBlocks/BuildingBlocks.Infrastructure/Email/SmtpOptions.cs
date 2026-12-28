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

    /// <summary>
    /// Enables online CRL/OCSP revocation checks during the TLS handshake.
    /// Defaults to false (matching .NET HttpClient/SslStream) because full chain,
    /// expiration, and hostname validation remain enforced while avoiding false rejections
    /// in environments with restricted CRL/OCSP reachability.
    /// </summary>
    public bool CheckCertificateRevocation { get; set; } = false;
}
