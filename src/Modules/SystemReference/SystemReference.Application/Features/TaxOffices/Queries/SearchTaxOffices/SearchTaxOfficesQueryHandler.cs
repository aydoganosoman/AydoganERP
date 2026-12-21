using System.Globalization;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.TaxOffices.Dtos;

namespace SystemReference.Application.Features.TaxOffices.Queries.SearchTaxOffices;

public class SearchTaxOfficesQueryHandler : IQueryHandler<SearchTaxOfficesQuery, IReadOnlyList<TaxOfficeDto>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private readonly ISystemReferenceDbContext _db;

    public SearchTaxOfficesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TaxOfficeDto>> Handle(SearchTaxOfficesQuery request, CancellationToken cancellationToken)
    {
        var plate = request.CityPlateCode?.Trim();
        if (request.CityId.HasValue)
        {
            plate = await _db.Cities
                .AsNoTracking()
                .Where(c => c.Id == request.CityId.Value)
                .Select(c => c.PlateCode)
                .FirstOrDefaultAsync(cancellationToken);

            if (plate is null)
                return Array.Empty<TaxOfficeDto>();
        }

        var query = _db.TaxOffices.AsNoTracking();
        if (!string.IsNullOrEmpty(plate))
            query = query.Where(t => t.CityPlateCode == plate.PadLeft(2, '0'));

        var offices = await query.ToListAsync(cancellationToken);
        var term = request.Query?.Trim().ToLower(Turkish);
        var result = offices
            .Where(t => string.IsNullOrEmpty(term) || t.Name.ToLower(Turkish).Contains(term) || t.Code.StartsWith(term))
            .OrderBy(t => t.CityName, StringComparer.Create(Turkish, false))
            .ThenBy(t => t.Name, StringComparer.Create(Turkish, false))
            .Select(t => new TaxOfficeDto(t.Code, t.Name, t.CityPlateCode, t.CityName));

        return (string.IsNullOrEmpty(plate) && string.IsNullOrEmpty(term) ? result.Take(100) : result).ToList();
    }
}
