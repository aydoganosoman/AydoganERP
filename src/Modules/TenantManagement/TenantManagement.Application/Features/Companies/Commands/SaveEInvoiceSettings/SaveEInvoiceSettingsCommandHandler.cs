using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Companies.Common;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;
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
                var message = request.Provider == EInvoiceProvider.AydoganGateway
                    ? "Yeni ayarlar için API anahtarı gerekli."
                    : "Yeni ayarlar için şifre gerekli.";
                throw new ValidationException([new ValidationFailure(nameof(request.Password), message)]);
            }

            settings = new CompanyEInvoiceSettings(company.TenantId, company.Id, Protect(request.Password!, company.Id));
            _db.EInvoiceSettings.Add(settings);
        }
        else if (hasNewPassword)
        {
            settings.ReplacePassword(Protect(request.Password!, company.Id));
        }

        var username = string.IsNullOrWhiteSpace(request.Username) && request.Provider == EInvoiceProvider.AydoganGateway
            ? "api-key"
            : request.Username ?? string.Empty;

        settings.Update(request.Provider, username, request.ConnectorGuid, request.IsTestMode, request.IsActive,
            _user.UserId ?? Guid.Empty);
        await _db.SaveChangesAsync(cancellationToken);

        return new EInvoiceSettingsDto(settings.Provider, settings.Username, true, settings.ConnectorGuid,
            settings.IsTestMode, settings.IsActive, settings.UpdatedAt);
    }

    private string Protect(string password, Guid companyId) =>
        _protector.Protect(password, CompanyEInvoiceSettings.PasswordPurpose(companyId));
}
