using Approvals.Application.Abstractions;
using Approvals.Application.Features.Policies.Dtos;
using Approvals.Contracts.Enums;
using BuildingBlocks.Application.Messaging;

namespace Approvals.Application.Features.Policies.Queries.ListApprovalPolicies;

public sealed record ListApprovalPoliciesQuery(
    ApprovalDocumentType? DocumentType = null,
    bool? IsActive = null) : IQuery<IReadOnlyList<ApprovalPolicyDto>>, IApprovalsRequest;
