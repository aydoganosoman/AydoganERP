namespace CompanySettings.Application.Abstractions;

public sealed record BroadcastVatRateRequest(
    string Code,
    string Name,
    decimal Rate,
    int? OkcDepartmentNo = null,
    bool IsDefault = false,
    bool IsActive = true,
    int SortOrder = 0,
    bool OverwriteExisting = false,
    Guid? TenantId = null);
