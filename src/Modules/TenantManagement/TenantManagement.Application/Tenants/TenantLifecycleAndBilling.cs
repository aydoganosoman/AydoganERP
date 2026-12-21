using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Tenants;

public record TenantLicenseEventDto(
    Guid Id,
    string EventType,
    string Summary,
    string? OldValue,
    string? NewValue,
    string? Note,
    Guid? PerformedByUserId,
    DateTime CreatedAt);

public record TenantBillingRecordDto(
    Guid Id,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    decimal TotalAmount,
    CurrencyCode Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    DateTime CreatedAt)
{
    public static TenantBillingRecordDto From(TenantBillingRecord r) => new(
        r.Id, r.PeriodStart, r.PeriodEnd, r.Amount, r.VatRate, r.TotalAmount, r.Currency,
        r.PaymentStatus, r.PaymentMethod, r.PaidAt, r.InvoiceNumber, r.Ettn, r.Notes, r.CreatedAt);
}

public record ListTenantLicenseEventsQuery(Guid TenantId, int Take = 50) : IRequest<IReadOnlyList<TenantLicenseEventDto>>;

public class ListTenantLicenseEventsHandler : IRequestHandler<ListTenantLicenseEventsQuery, IReadOnlyList<TenantLicenseEventDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ListTenantLicenseEventsHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantLicenseEventDto>> Handle(ListTenantLicenseEventsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();
        var take = Math.Clamp(request.Take, 1, 200);

        return await _db.TenantLicenseEvents.AsNoTracking()
            .Where(e => e.TenantId == request.TenantId)
            .OrderByDescending(e => e.CreatedAt)
            .Take(take)
            .Select(e => new TenantLicenseEventDto(
                e.Id, e.EventType, e.Summary, e.OldValue, e.NewValue, e.Note, e.PerformedByUserId, e.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}

public record ListTenantBillingRecordsQuery(Guid TenantId) : IRequest<IReadOnlyList<TenantBillingRecordDto>>;

public class ListTenantBillingRecordsHandler : IRequestHandler<ListTenantBillingRecordsQuery, IReadOnlyList<TenantBillingRecordDto>>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public ListTenantBillingRecordsHandler(ITenantManagementDbContext db, ICurrentUserService user)
    {
        _db = db;
        _user = user;
    }

    public async Task<IReadOnlyList<TenantBillingRecordDto>> Handle(ListTenantBillingRecordsQuery request, CancellationToken cancellationToken)
    {
        _user.RequireSuperAdmin();

        var records = await _db.TenantBillingRecords.AsNoTracking()
            .Where(r => r.TenantId == request.TenantId)
            .OrderByDescending(r => r.PeriodEnd)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

        return records.Select(TenantBillingRecordDto.From).ToList();
    }
}

public record CreateTenantBillingRecordCommand(
    Guid TenantId,
    DateTime PeriodStart,
    DateTime PeriodEnd,
    decimal Amount,
    decimal VatRate,
    CurrencyCode Currency,
    BillingPaymentStatus PaymentStatus,
    BillingPaymentMethod PaymentMethod,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes,
    bool ExtendLicenseToPeriodEnd = false) : IRequest<TenantBillingRecordDto>;

public class CreateTenantBillingRecordValidator : AbstractValidator<CreateTenantBillingRecordCommand>
{
    public CreateTenantBillingRecordValidator()
    {
        RuleFor(c => c.PeriodEnd)
            .GreaterThanOrEqualTo(c => c.PeriodStart)
            .WithMessage("Dönem bitiş tarihi başlangıç tarihinden önce olamaz.");
        RuleFor(c => c.Amount).GreaterThanOrEqualTo(0);
        RuleFor(c => c.VatRate).InclusiveBetween(0, 100);
        RuleFor(c => c.Currency).IsInEnum();
        RuleFor(c => c.PaymentStatus).IsInEnum();
        RuleFor(c => c.PaymentMethod).IsInEnum();
        RuleFor(c => c.InvoiceNumber).MaximumLength(50);
        RuleFor(c => c.Ettn).MaximumLength(50);
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}

public class CreateTenantBillingRecordHandler : IRequestHandler<CreateTenantBillingRecordCommand, TenantBillingRecordDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public CreateTenantBillingRecordHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record UpdateTenantBillingRecordCommand(
    Guid TenantId,
    Guid RecordId,
    BillingPaymentStatus PaymentStatus,
    DateTime? PaidAt,
    string? InvoiceNumber,
    string? Ettn,
    string? Notes) : IRequest<TenantBillingRecordDto>;

public class UpdateTenantBillingRecordValidator : AbstractValidator<UpdateTenantBillingRecordCommand>
{
    public UpdateTenantBillingRecordValidator()
    {
        RuleFor(c => c.PaymentStatus).IsInEnum();
        RuleFor(c => c.InvoiceNumber).MaximumLength(50);
        RuleFor(c => c.Ettn).MaximumLength(50);
        RuleFor(c => c.Notes).MaximumLength(500);
    }
}

public class UpdateTenantBillingRecordHandler : IRequestHandler<UpdateTenantBillingRecordCommand, TenantBillingRecordDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public UpdateTenantBillingRecordHandler(ITenantManagementDbContext db, ICurrentUserService user)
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

public record DeleteTenantBillingRecordCommand(Guid TenantId, Guid RecordId) : IRequest<bool>;

public class DeleteTenantBillingRecordHandler : IRequestHandler<DeleteTenantBillingRecordCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ICurrentUserService _user;

    public DeleteTenantBillingRecordHandler(ITenantManagementDbContext db, ICurrentUserService user)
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
