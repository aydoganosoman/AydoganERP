using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Domain.Entities;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;

public class SaveEInvoiceSettingsCommandHandler : ICommandHandler<SaveEInvoiceSettingsCommand, EInvoiceSettingsDto>
{
    private readonly ITenantManagementDbContext _db;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly ISecretProtector _protector;

    public SaveEInvoiceSettingsCommandHandler(
        ITenantManagementDbContext db,
        ITenantContext context,
        ICurrentUserService user,
        ISecretProtector protector)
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
                throw new ValidationException([new ValidationFailure(nameof(request.Password), "Yeni ayarlar için şifre gerekli.")]);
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
