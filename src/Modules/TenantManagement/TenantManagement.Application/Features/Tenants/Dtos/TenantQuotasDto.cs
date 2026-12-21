namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantQuotasDto(
    int? UserLimit,
    int? UserLimitOverride,
    int? CompanyLimit,
    int? CompanyLimitOverride,
    int? StorageQuotaMb,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimit,
    int? MonthlyEInvoiceLimitOverride,
    long UsedStorageBytes,
    int CurrentMonthEInvoiceCount);
