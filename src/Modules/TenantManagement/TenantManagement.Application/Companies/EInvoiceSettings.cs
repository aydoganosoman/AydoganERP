using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Companies;

/// <summary>Never carries the password: callers only learn whether one is stored.</summary>
public record EInvoiceSettingsDto(EInvoiceProvider Provider, string Username, bool HasPassword, string? ConnectorGuid,
    bool IsTestMode, bool IsActive, DateTime UpdatedAt);

internal static class ActiveCompany
{
    /// <summary>Company settings always belong to the company in the caller's token.</summary>
    public static async Task<Company> GetAsync(ITenantManagementDbContext db, ITenantContext context, CancellationToken cancellationToken)
    {
        var tenantId = context.TenantId ?? throw new ForbiddenAccessException();
        var companyId = context.CompanyId ?? throw new ForbiddenAccessException();

        return await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), companyId);
    }
}

/// <summary>The active company's integrator account, or null while none is set up.</summary>
public record GetEInvoiceSettingsQuery : IRequest<EInvoiceSettingsDto?>;

public class GetEInvoiceSettingsHandler : IRequestHandler<GetEInvoiceSettingsQuery, EInvoiceSettingsDto?>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    public GetEInvoiceSettingsHandler(ITenantManagementDbContext db, ITenantContext context)
    {
        _db = db;
        _context = context;
    }

    public async Task<EInvoiceSettingsDto?> Handle(GetEInvoiceSettingsQuery request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompany.GetAsync(_db, _context, cancellationToken);
        var settings = await _db.EInvoiceSettings.AsNoTracking().FirstOrDefaultAsync(s => s.CompanyId == company.Id, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        return new EInvoiceSettingsDto(settings.Provider, settings.Username, true, settings.ConnectorGuid,
            settings.IsTestMode, settings.IsActive, settings.UpdatedAt);
    }
}

/// <summary>Leave Password empty on an update to keep the stored one.</summary>
public record SaveEInvoiceSettingsCommand(EInvoiceProvider Provider, string Username, string? Password, string? ConnectorGuid,
    bool IsTestMode, bool IsActive = true) : IRequest<EInvoiceSettingsDto>;

public class SaveEInvoiceSettingsValidator : AbstractValidator<SaveEInvoiceSettingsCommand>
{
    public SaveEInvoiceSettingsValidator()
    {
        RuleFor(c => c.Provider).IsInEnum();
        RuleFor(c => c.Username).NotEmpty().MaximumLength(150);
        RuleFor(c => c.Password).MaximumLength(200);
        RuleFor(c => c.ConnectorGuid).MaximumLength(100);
    }
}

public class SaveEInvoiceSettingsHandler : IRequestHandler<SaveEInvoiceSettingsCommand, EInvoiceSettingsDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly ISecretProtector _protector;

    public SaveEInvoiceSettingsHandler(ITenantManagementDbContext db, ITenantContext context, ICurrentUserService user, ISecretProtector protector)
    {
        _db = db;
        _context = context;
        _user = user;
        _protector = protector;
    }

    public async Task<EInvoiceSettingsDto> Handle(SaveEInvoiceSettingsCommand request, CancellationToken cancellationToken)
    {
        var company = await ActiveCompany.GetAsync(_db, _context, cancellationToken);
        var settings = await _db.EInvoiceSettings.FirstOrDefaultAsync(s => s.CompanyId == company.Id, cancellationToken);
        var hasNewPassword = !string.IsNullOrEmpty(request.Password);

        if (settings == null)
        {
            if (!hasNewPassword)
            {
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure(nameof(request.Password), "Yeni ayarlar için şifre gerekli.") });
            }

            settings = new CompanyEInvoiceSettings(company.TenantId, company.Id, Protect(request.Password!, company.Id));
            _db.EInvoiceSettings.Add(settings);
        }
        else if (hasNewPassword)
        {
            settings.ReplacePassword(Protect(request.Password!, company.Id));
        }

        settings.Update(request.Provider, request.Username, request.ConnectorGuid, request.IsTestMode, request.IsActive,
            _user.UserId ?? Guid.Empty);
        await _db.SaveChangesAsync(cancellationToken);

        return new EInvoiceSettingsDto(settings.Provider, settings.Username, true, settings.ConnectorGuid,
            settings.IsTestMode, settings.IsActive, settings.UpdatedAt);
    }

    private string Protect(string password, Guid companyId) =>
        _protector.Protect(password, CompanyEInvoiceSettings.PasswordPurpose(companyId));
}

public record DeleteEInvoiceSettingsCommand : IRequest<bool>;

public class DeleteEInvoiceSettingsHandler : IRequestHandler<DeleteEInvoiceSettingsCommand, bool>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;

    public DeleteEInvoiceSettingsHandler(ITenantManagementDbContext db, ITenantContext context)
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
