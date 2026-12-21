using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;

namespace TenantManagement.Application.Features.Companies.Queries.GetEInvoiceSettings;

public class GetEInvoiceSettingsQueryHandler : IQueryHandler<GetEInvoiceSettingsQuery, EInvoiceSettingsDto?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    public GetEInvoiceSettingsQueryHandler(ITenantManagementDbContext db, ITenantContext context)
    {
        _db = db;
        _context = context;
    }

    public async Task<EInvoiceSettingsDto?> Handle(GetEInvoiceSettingsQuery request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompany.GetReadOnlyAsync(_db, _context, cancellationToken);
        var settings = await _db.EInvoiceSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.CompanyId == company.Id, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        return new EInvoiceSettingsDto(settings.Provider, settings.Username, true, settings.ConnectorGuid,
            settings.IsTestMode, settings.IsActive, settings.UpdatedAt);
    }
}
