using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Branches.Queries.ListBranches;

public sealed record ListBranchesQuery(
    BranchStatus? Status = null,
    BranchType? Type = null,
    string? Q = null) : IQuery<IReadOnlyList<BranchDto>>;
