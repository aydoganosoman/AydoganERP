using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Requests.Queries.GetApprovalRequestById;

public sealed record GetApprovalRequestByIdQuery(Guid Id) : IQuery<ApprovalRequestDetailDto>, IApprovalsRequest;
