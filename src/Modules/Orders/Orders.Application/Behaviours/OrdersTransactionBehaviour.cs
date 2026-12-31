using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Orders.Application.Abstractions;

namespace Orders.Application.Behaviours;

public class OrdersTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IOrdersRequest
{
    public OrdersTransactionBehaviour(IOrdersDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
