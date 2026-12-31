using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Requests.Commands.ApproveRequest;

public sealed record ApproveRequestCommand(Guid Id, string? Comment = null)
    : ICommand<ApprovalRequestDetailDto>, IApprovalsRequest;
