using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Branches.Dtos;

namespace TenantManagement.Application.Features.Branches.Queries.GetBranchById;

public sealed record GetBranchByIdQuery(Guid Id) : IQuery<BranchDto>;
