using BuildingBlocks.Application.Common.Behaviours;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Behaviours;

public class CompanySettingsTransactionBehaviour<TRequest, TResponse> : TenantTransactionBehaviour<TRequest, TResponse>
    where TRequest : notnull, ICompanySettingsRequest
{
    public CompanySettingsTransactionBehaviour(ICompanySettingsDbContext db, ITenantContext tenantContext)
        : base(db.Database, tenantContext)
    {
    }
}
