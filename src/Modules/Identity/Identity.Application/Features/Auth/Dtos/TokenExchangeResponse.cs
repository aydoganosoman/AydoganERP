using TenantManagement.Contracts;

namespace Identity.Application.Features.Auth.Dtos;

public record TokenExchangeResponse(
    string AccessToken,
    Guid TenantId,
    string TenantName,
    Guid CompanyId,
    string CompanyName,
    IReadOnlyList<CompanyInfo> Companies,
    List<string> Roles,
    List<string> Permissions,
    string? LicenseStatus = null,
    DateTime? LicenseEndsAt = null,
    DateTime? TrialEndsAt = null,
    int? RemainingDays = null,
    IReadOnlyList<string>? Features = null,
    Guid? BranchId = null,
    string? BranchName = null,
    bool IsAllBranchesScope = false,
    bool CanAccessAllBranches = false,
    IReadOnlyList<BranchInfo>? Branches = null);
