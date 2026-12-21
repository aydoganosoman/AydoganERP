using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.TenantBilling.Commands.UpdateTenantBillingRecord;

public class UpdateTenantBillingRecordCommandHandler : ICommandHandler<UpdateTenantBillingRecordCommand, TenantBillingRecordDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantBillingRecordCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantBillingRecordDto> Handle(UpdateTenantBillingRecordCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var record = await _db.TenantBillingRecords
            .FirstOrDefaultAsync(r => r.Id == request.RecordId && r.TenantId == request.TenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantBillingRecord), request.RecordId);

        var oldStatus = record.PaymentStatus;
        record.UpdatePayment(request.PaymentStatus, request.PaidAt, request.InvoiceNumber, request.Ettn, request.Notes);

        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            request.TenantId,
            "BillingRecordUpdated",
            $"Ödeme kaydı güncellendi ({record.PeriodStart:dd.MM.yyyy} - {record.PeriodEnd:dd.MM.yyyy}).",
            oldValue: oldStatus.ToString(),
            newValue: record.PaymentStatus.ToString(),
            note: record.InvoiceNumber,
            performedByUserId: _user.UserId));

        await _db.SaveChangesAsync(cancellationToken);
        return TenantBillingRecordDto.From(record);
    }
}
