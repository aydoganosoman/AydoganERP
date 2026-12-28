using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.VatRates.Commands.UpdateVatRate;

public sealed class UpdateVatRateCommandHandler(ICompanySettingsDbContext db)
    : ICommandHandler<UpdateVatRateCommand, CompanyVatRateDto>
{
    public async Task<CompanyVatRateDto> Handle(UpdateVatRateCommand request, CancellationToken cancellationToken)
    {
        var vatRate = await db.VatRates.FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CompanyVatRate), request.Id);

        var code = CompanyVatRate.NormalizeCode(request.Code);
        var duplicate = await db.VatRates.AsNoTracking()
            .AnyAsync(v => v.Id != vatRate.Id && v.Code == code, cancellationToken);
        Guard.Against(duplicate, $"'{code}' kodlu KDV oranı zaten mevcut.");

        if (request.IsDefault && !vatRate.IsDefault)
        {
            var currentDefaults = await db.VatRates
                .Where(v => v.Id != vatRate.Id && v.IsDefault)
                .ToListAsync(cancellationToken);
            foreach (var current in currentDefaults)
            {
                current.UnsetDefault();
            }
            if (currentDefaults.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        vatRate.Update(code, request.Name, request.Rate, request.OkcDepartmentNo, request.IsDefault, request.IsActive, request.SortOrder);
        await db.SaveChangesAsync(cancellationToken);

        return CompanyVatRateDto.From(vatRate);
    }
}
