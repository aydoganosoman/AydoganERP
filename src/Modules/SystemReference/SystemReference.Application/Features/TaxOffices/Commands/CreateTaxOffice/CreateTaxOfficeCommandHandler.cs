using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.TaxOffices.Dtos;
using SystemReference.Domain.Entities;

namespace SystemReference.Application.Features.TaxOffices.Commands.CreateTaxOffice;

public sealed class CreateTaxOfficeCommandHandler(ISystemReferenceDbContext db)
    : ICommandHandler<CreateTaxOfficeCommand, TaxOfficeDto>
{
    public async Task<TaxOfficeDto> Handle(CreateTaxOfficeCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var plate = request.CityPlateCode.Trim().PadLeft(2, '0');

        var exists = await db.TaxOffices.AsNoTracking().AnyAsync(t => t.Code == code, cancellationToken);
        Guard.Against(exists, $"'{code}' kodlu vergi dairesi zaten mevcut.");

        var cityName = request.CityName?.Trim();
        if (string.IsNullOrWhiteSpace(cityName))
        {
            cityName = await db.Cities.AsNoTracking()
                .Where(c => c.PlateCode == plate)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
            Guard.Against(string.IsNullOrWhiteSpace(cityName), $"'{plate}' plaka kodlu il bulunamadı.");
        }

        var office = new TaxOffice(code, request.Name, plate, cityName!);
        db.TaxOffices.Add(office);
        await db.SaveChangesAsync(cancellationToken);

        return new TaxOfficeDto(office.Code, office.Name, office.CityPlateCode, office.CityName);
    }
}
