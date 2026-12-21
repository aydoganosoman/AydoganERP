using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;

namespace Finance.Application.Behaviours;

public class FinanceTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IFinanceRequest
{
    public FinanceTransactionBehaviour(IFinanceDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext) { }
}
