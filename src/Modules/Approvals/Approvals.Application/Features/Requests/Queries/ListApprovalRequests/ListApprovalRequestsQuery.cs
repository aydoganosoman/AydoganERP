using Approvals.Application.Abstractions;
using Approvals.Application.Features.Requests.Dtos;
using Approvals.Contracts.Enums;
using Approvals.Domain.Enums;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Requests.Queries.ListApprovalRequests;

public sealed record ListApprovalRequestsQuery(
    ApprovalRequestStatus? Status = null,
    ApprovalDocumentType? DocumentType = null,
    Guid? DocumentId = null) : IQuery<IReadOnlyList<ApprovalRequestDto>>, IApprovalsRequest;
