using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Branches.Dtos;

namespace TenantManagement.Application.Features.Branches.Commands.SetDefaultBranch;

public sealed record SetDefaultBranchCommand(Guid Id) : ICommand<BranchDto>;
