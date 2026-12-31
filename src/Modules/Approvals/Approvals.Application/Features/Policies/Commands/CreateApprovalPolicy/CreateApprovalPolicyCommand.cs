using Approvals.Application.Abstractions;
using Approvals.Application.Features.Policies.Dtos;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Policies.Commands.CreateApprovalPolicy;

public sealed record CreateApprovalPolicyCommand(
    string Name,
    ApprovalDocumentType DocumentType,
    decimal? MinAmount,
    decimal? MaxAmount,
    string? Currency,
    Guid? BranchId,
    bool IsActive,
    int Priority,
    IReadOnlyList<ApprovalPolicyStepInput> Steps) : ICommand<ApprovalPolicyDto>, IApprovalsRequest;
