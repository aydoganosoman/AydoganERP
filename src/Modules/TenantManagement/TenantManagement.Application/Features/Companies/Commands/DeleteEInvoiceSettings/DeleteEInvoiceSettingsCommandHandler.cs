using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Companies.Commands.DeleteEInvoiceSettings;

public class DeleteEInvoiceSettingsCommandHandler : ICommandHandler<DeleteEInvoiceSettingsCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    public DeleteEInvoiceSettingsCommandHandler(ITenantManagementDbContext db, ITenantContext context)
    {
        _db = db;
        _context = context;
    }

    public async Task<bool> Handle(DeleteEInvoiceSettingsCommand request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompany.GetAsync(_db, _context, cancellationToken);
        var settings = await _db.EInvoiceSettings.FirstOrDefaultAsync(s => s.CompanyId == company.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyEInvoiceSettings), company.Id);

        _db.EInvoiceSettings.Remove(settings);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
