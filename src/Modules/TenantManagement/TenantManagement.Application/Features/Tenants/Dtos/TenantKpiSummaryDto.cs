namespace TenantManagement.Application.Features.Tenants.Dtos;

public record TenantKpiSummaryDto(
    int TotalCount,
    int ActiveCount,
    int TrialCount,
    int GracePeriodCount,
    int ExpiringSoonCount,
    int ExpiredCount,
    int SuspendedCount,
    int MissingBillingInfoCount);
