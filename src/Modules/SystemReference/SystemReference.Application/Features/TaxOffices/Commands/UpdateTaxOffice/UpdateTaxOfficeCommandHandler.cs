using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.TaxOffices.Dtos;
using SystemReference.Domain.Entities;

namespace SystemReference.Application.Features.TaxOffices.Commands.UpdateTaxOffice;

public sealed class UpdateTaxOfficeCommandHandler(ISystemReferenceDbContext db)
    : ICommandHandler<UpdateTaxOfficeCommand, TaxOfficeDto>
{
    public async Task<TaxOfficeDto> Handle(UpdateTaxOfficeCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var office = await db.TaxOffices.FirstOrDefaultAsync(t => t.Code == code, cancellationToken)
            ?? throw new NotFoundException(nameof(TaxOffice), code);

        var plate = request.CityPlateCode.Trim().PadLeft(2, '0');
        var cityName = request.CityName?.Trim();
        if (string.IsNullOrWhiteSpace(cityName))
        {
            cityName = await db.Cities.AsNoTracking()
                .Where(c => c.PlateCode == plate)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
            Guard.Against(string.IsNullOrWhiteSpace(cityName), $"'{plate}' plaka kodlu il bulunamadı.");
        }

        office.Update(request.Name, plate, cityName!);
        await db.SaveChangesAsync(cancellationToken);

        return new TaxOfficeDto(office.Code, office.Name, office.CityPlateCode, office.CityName);
    }
}
