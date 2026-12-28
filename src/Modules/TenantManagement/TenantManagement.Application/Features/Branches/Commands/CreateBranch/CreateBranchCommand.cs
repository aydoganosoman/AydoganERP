using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Branches.Commands.CreateBranch;

public sealed record CreateBranchCommand(
    string Code,
    string Name,
    BranchType Type = BranchType.Branch,
    Guid? CityId = null,
    Guid? DistrictId = null,
    string? AddressLine = null,
    string? Phone = null,
    string? Email = null,
    string? ManagerName = null,
    Guid? DefaultCashAccountId = null) : ICommand<BranchDto>;
