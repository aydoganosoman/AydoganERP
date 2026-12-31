using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Requests.Commands.CancelApprovalRequest;

public sealed record CancelApprovalRequestCommand(Guid Id, string? Reason = null)
    : ICommand<ApprovalRequestDetailDto>, IApprovalsRequest;
