using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.DeleteTenantBillingRecord;

public class DeleteTenantBillingRecordCommandHandler : ICommandHandler<DeleteTenantBillingRecordCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public DeleteTenantBillingRecordCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<bool> Handle(DeleteTenantBillingRecordCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var record = await _db.TenantBillingRecords
            .FirstOrDefaultAsync(r => r.Id == request.RecordId && r.TenantId == request.TenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantBillingRecord), request.RecordId);

        _db.TenantBillingRecords.Remove(record);
        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            request.TenantId,
            "BillingRecordDeleted",
            $"Ödeme kaydı silindi ({record.PeriodStart:dd.MM.yyyy} - {record.PeriodEnd:dd.MM.yyyy}, {record.TotalAmount:N2} {record.Currency}).",
            oldValue: record.InvoiceNumber,
            newValue: null,
            note: null,
            performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
