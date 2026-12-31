using Approvals.Application.Abstractions;
using Approvals.Domain.Entities;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Approvals.Application.Features.Policies.Commands.DeleteApprovalPolicy;

public sealed class DeleteApprovalPolicyCommandHandler(IApprovalsDbContext db)
    : ICommandHandler<DeleteApprovalPolicyCommand, bool>
{
    public async Task<bool> Handle(DeleteApprovalPolicyCommand request, CancellationToken cancellationToken)
    {
        var policy = await db.ApprovalPolicies
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalPolicy), request.Id);

        db.ApprovalPolicies.Remove(policy);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
