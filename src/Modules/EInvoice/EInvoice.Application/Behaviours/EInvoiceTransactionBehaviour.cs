using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Application.Abstractions;

namespace EInvoice.Application.Behaviours;

public class EInvoiceTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, IEInvoiceRequest
{
    public EInvoiceTransactionBehaviour(IEInvoiceDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
