using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.VatRates.Commands.CreateVatRate;

public sealed class CreateVatRateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<CreateVatRateCommand, CompanyVatRateDto>
{
    public async Task<CompanyVatRateDto> Handle(CreateVatRateCommand request, CancellationToken cancellationToken)
    {
        var code = CompanyVatRate.NormalizeCode(request.Code);
        var exists = await db.VatRates.AsNoTracking().AnyAsync(v => v.Code == code, cancellationToken);
        Guard.Against(exists, $"'{code}' kodlu KDV oranı zaten mevcut.");

        if (request.IsDefault)
        {
            var currentDefaults = await db.VatRates.Where(v => v.IsDefault).ToListAsync(cancellationToken);
            foreach (var current in currentDefaults)
            {
                current.UnsetDefault();
            }
            if (currentDefaults.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var vatRate = new CompanyVatRate(
            Guid.NewGuid(),
            code,
            request.Name,
            request.Rate,
            request.OkcDepartmentNo,
            request.IsDefault,
            request.IsActive,
            request.SortOrder);

        db.VatRates.Add(vatRate);
        await db.SaveChangesAsync(cancellationToken);

        return CompanyVatRateDto.From(vatRate);
    }
}
