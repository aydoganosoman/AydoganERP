using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Features.Branches.Dtos;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.Branches.Commands.ChangeBranchStatus;

public sealed record ChangeBranchStatusCommand(Guid Id, BranchStatus Status) : ICommand<BranchDto>;
