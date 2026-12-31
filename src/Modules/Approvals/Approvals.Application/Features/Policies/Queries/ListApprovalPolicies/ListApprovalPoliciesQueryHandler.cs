using Approvals.Application.Abstractions;
using Approvals.Application.Features.Policies.Dtos;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Policies.Queries.ListApprovalPolicies;

public sealed class ListApprovalPoliciesQueryHandler(IApprovalsDbContext db)
    : IQueryHandler<ListApprovalPoliciesQuery, IReadOnlyList<ApprovalPolicyDto>>
{
    public async Task<IReadOnlyList<ApprovalPolicyDto>> Handle(
        ListApprovalPoliciesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.ApprovalPolicies
            .AsNoTracking()
            .Include(p => p.Steps)
            .AsQueryable();

        if (request.DocumentType.HasValue)
        {
            query = query.Where(p => p.DocumentType == request.DocumentType.Value);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(p => p.IsActive == request.IsActive.Value);
        }

        var policies = await query
            .OrderByDescending(p => p.Priority)
            .ThenBy(p => p.Name)
            .ToListAsync(cancellationToken);

        return policies.Select(p => new ApprovalPolicyDto(
            p.Id,
            p.Name,
            p.DocumentType,
            p.MinAmount,
            p.MaxAmount,
            p.Currency,
            p.BranchId,
            p.IsActive,
            p.Priority,
            p.CreatedAtUtc,
            p.UpdatedAtUtc,
            p.Steps
                .OrderBy(s => s.StepOrder)
                .Select(s => new ApprovalPolicyStepDto(
                    s.Id,
                    s.StepOrder,
                    s.Name,
                    s.ApproverRoleName,
                    s.ApproverUserId,
                    s.RequireAll))
                .ToList()))
            .ToList();
    }
}
