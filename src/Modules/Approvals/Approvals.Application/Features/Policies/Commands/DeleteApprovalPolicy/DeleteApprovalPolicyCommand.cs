using Approvals.Application.Abstractions;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Policies.Commands.DeleteApprovalPolicy;

public sealed record DeleteApprovalPolicyCommand(Guid Id) : ICommand<bool>, IApprovalsRequest;
