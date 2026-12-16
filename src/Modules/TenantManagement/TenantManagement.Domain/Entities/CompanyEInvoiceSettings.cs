using System;

namespace TenantManagement.Domain.Entities;

public enum EInvoiceProvider
{
    MySoft = 1,
    Bien = 2
}

/// <summary>
/// A company's e-invoice integrator account. The password is stored encrypted; the service
/// address is not configurable per tenant, so it cannot be pointed at internal hosts.
/// </summary>
public class CompanyEInvoiceSettings
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid CompanyId { get; private set; }
    public EInvoiceProvider Provider { get; private set; }
    public string Username { get; private set; } = null!;
    public string EncryptedPassword { get; private set; } = null!;
    public string? ConnectorGuid { get; private set; }
    public bool IsTestMode { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    // EF Core Constructor
    private CompanyEInvoiceSettings() { }

    public CompanyEInvoiceSettings(Guid tenantId, Guid companyId, string encryptedPassword)
    {
        Id = Guid.NewGuid();
        TenantId = tenantId;
        CompanyId = companyId;
        EncryptedPassword = encryptedPassword;
    }

    /// <summary>The purpose that binds an encrypted password to this company.</summary>
    public static string PasswordPurpose(Guid companyId) => $"einvoice-password:{companyId}";

    public void Update(EInvoiceProvider provider, string username, string? connectorGuid, bool isTestMode, bool isActive, Guid userId)
    {
        Provider = provider;
        Username = username.Trim();
        ConnectorGuid = string.IsNullOrWhiteSpace(connectorGuid) ? null : connectorGuid.Trim();
        IsTestMode = isTestMode;
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
        UpdatedByUserId = userId;
    }

    public void ReplacePassword(string encryptedPassword) => EncryptedPassword = encryptedPassword;
}
