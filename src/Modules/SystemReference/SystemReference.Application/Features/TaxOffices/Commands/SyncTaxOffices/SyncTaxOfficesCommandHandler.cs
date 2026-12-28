using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Domain.Entities;

namespace SystemReference.Application.Features.TaxOffices.Commands.SyncTaxOffices;

public sealed class SyncTaxOfficesCommandHandler(ISystemReferenceDbContext db)
    : ICommandHandler<SyncTaxOfficesCommand, SyncTaxOfficesResultDto>
{
    public async Task<SyncTaxOfficesResultDto> Handle(
        SyncTaxOfficesCommand request,
        CancellationToken cancellationToken)
    {
        var cityNamesByPlate = await db.Cities.AsNoTracking()
            .ToDictionaryAsync(c => c.PlateCode, c => c.Name, cancellationToken);

        var existingByCode = await db.TaxOffices.ToDictionaryAsync(t => t.Code, cancellationToken);
        var added = 0;
        var updated = 0;

        foreach (var item in request.Items)
        {
            var code = item.Code.Trim();
            var plate = item.CityPlateCode.Trim().PadLeft(2, '0');
            var name = item.Name.Trim();
            var cityName = !string.IsNullOrWhiteSpace(item.CityName)
                ? item.CityName.Trim()
                : cityNamesByPlate.GetValueOrDefault(plate);
            Guard.Against(string.IsNullOrWhiteSpace(cityName), $"'{plate}' plaka kodlu il bulunamadı.");

            if (existingByCode.TryGetValue(code, out var existing))
            {
                if (!string.Equals(existing.Name, name, StringComparison.Ordinal)
                    || !string.Equals(existing.CityPlateCode, plate, StringComparison.Ordinal)
                    || !string.Equals(existing.CityName, cityName, StringComparison.Ordinal))
                {
                    existing.Update(name, plate, cityName!);
                    updated++;
                }
            }
            else
            {
                var created = new TaxOffice(code, name, plate, cityName!);
                db.TaxOffices.Add(created);
                existingByCode[code] = created;
                added++;
            }
        }

        if (added > 0 || updated > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return new SyncTaxOfficesResultDto(added, updated);
    }
}
