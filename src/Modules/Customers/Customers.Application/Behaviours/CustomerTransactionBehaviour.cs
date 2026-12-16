using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using Customers.Application.Abstractions;

namespace Customers.Application.Behaviours;

public class CustomerTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, ICustomerRequest
{
    public CustomerTransactionBehaviour(ICustomerDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
