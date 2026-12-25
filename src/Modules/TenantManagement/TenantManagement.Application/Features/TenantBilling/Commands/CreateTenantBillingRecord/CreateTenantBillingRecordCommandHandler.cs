using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.TenantBilling.Dtos;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Application.Features.TenantBilling.Commands.CreateTenantBillingRecord;

public class CreateTenantBillingRecordCommandHandler : ICommandHandler<CreateTenantBillingRecordCommand, TenantBillingRecordDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public CreateTenantBillingRecordCommandHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<TenantBillingRecordDto> Handle(CreateTenantBillingRecordCommand request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var tenant = await _db.GetTenantAsync(request.TenantId, cancellationToken);
        var record = new TenantBillingRecord(
            tenant.Id,
            request.PeriodStart,
            request.PeriodEnd,
            request.Amount,
            request.VatRate,
            request.Currency,
            request.PaymentStatus,
            request.PaymentMethod,
            request.PaidAt,
            request.InvoiceNumber,
            request.Ettn,
            request.Notes,
            _user.UserId);

        _db.TenantBillingRecords.Add(record);

        var summary = $"Abonelik ödeme/fatura kaydı eklendi ({record.PeriodStart:dd.MM.yyyy} - {record.PeriodEnd:dd.MM.yyyy}, {record.TotalAmount:N2} {record.Currency}).";
        _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
            tenant.Id,
            "BillingRecordAdded",
            summary,
            oldValue: null,
            newValue: record.InvoiceNumber ?? record.PaymentStatus.ToString(),
            note: record.Notes,
            performedByUserId: _user.UserId));

        if (request.ExtendLicenseToPeriodEnd)
        {
            var oldEnd = tenant.LicenseEndsAt?.ToString("dd.MM.yyyy") ?? "Süresiz";
            tenant.UpdateLicense(
                LicenseStatus.Active,
                tenant.LicenseStartsAt ?? record.PeriodStart,
                record.PeriodEnd,
                tenant.TrialEndsAt,
                tenant.GracePeriodDays);

            _db.TenantLicenseEvents.Add(TenantLicenseEvent.Create(
                tenant.Id,
                "LicenseUpdated",
                $"Yenileme kaydı ile lisans {record.PeriodEnd:dd.MM.yyyy} tarihine uzatıldı.",
                oldValue: oldEnd,
                newValue: record.PeriodEnd.ToString("dd.MM.yyyy"),
                note: record.InvoiceNumber,
                performedByUserId: _user.UserId));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return TenantBillingRecordDto.From(record);
    }
}
