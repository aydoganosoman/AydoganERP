using BuildingBlocks.Application.OpenApi;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Branches.Dtos;

public sealed record BranchDto(
    Guid Id,
    Guid CompanyId,
    [property: ApiField(Sortable = true, Filterable = true)] string Code,
    [property: ApiField(Sortable = true, Filterable = true)] string Name,
    [property: ApiField(Sortable = true, Filterable = true)] BranchType Type,
    [property: ApiField(Sortable = true, Filterable = true)] BranchStatus Status,
    [property: ApiField(Sortable = true, Filterable = true)] bool IsDefault,
    Guid? CityId,
    Guid? DistrictId,
    string? AddressLine,
    string? Phone,
    string? Email,
    string? ManagerName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid? DefaultCashAccountId = null)
{
    public static BranchDto From(Branch b) => new(
        b.Id,
        b.CompanyId,
        b.Code,
        b.Name,
        b.Type,
        b.Status,
        b.IsDefault,
        b.CityId,
        b.DistrictId,
        b.AddressLine,
        b.Phone,
        b.Email,
        b.ManagerName,
        b.CreatedAt,
        b.UpdatedAt,
        b.DefaultCashAccountId);
}
