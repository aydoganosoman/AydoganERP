using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Requests.Commands.RejectRequest;

public sealed record RejectRequestCommand(Guid Id, string Reason)
    : ICommand<ApprovalRequestDetailDto>, IApprovalsRequest;
