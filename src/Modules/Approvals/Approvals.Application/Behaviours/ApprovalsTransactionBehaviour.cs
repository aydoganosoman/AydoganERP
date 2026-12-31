using Approvals.Application.Abstractions;
using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;

namespace Approvals.Application.Behaviours;

public class ApprovalsTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IApprovalsRequest
{
    public ApprovalsTransactionBehaviour(IApprovalsDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
