using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Application.Abstractions;

public interface IFinanceRequest;

public class FinanceTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IFinanceRequest
{
    public FinanceTransactionBehaviour(IFinanceDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
