using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Behaviours;

public class InventoryTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IInventoryRequest
{
    public InventoryTransactionBehaviour(IInventoryDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
