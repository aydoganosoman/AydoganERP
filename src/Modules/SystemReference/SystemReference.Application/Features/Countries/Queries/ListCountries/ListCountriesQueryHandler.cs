using System.Globalization;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;

namespace SystemReference.Application.Features.Countries.Queries.ListCountries;

public class ListCountriesQueryHandler : IQueryHandler<ListCountriesQuery, IReadOnlyList<CountryDto>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private readonly ISystemReferenceDbContext _db;

    public ListCountriesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CountryDto>> Handle(
        ListCountriesQuery request,
        CancellationToken cancellationToken
    )
    {
        var query = _db.Countries.AsNoTracking();
        if (request.IsActive.HasValue)
            query = query.Where(c => c.IsActive == request.IsActive.Value);

        var items = await query.ToListAsync(cancellationToken);
        var term = request.Query?.Trim();
        var lowerTr = term?.ToLower(Turkish);

        return items
            .Where(c =>
                string.IsNullOrEmpty(term)
                || c.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || c.Iso3.Contains(term, StringComparison.OrdinalIgnoreCase)
                || c.NameEn.Contains(term, StringComparison.OrdinalIgnoreCase)
                || c.NameTr.ToLower(Turkish).Contains(lowerTr!)
            )
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.NameTr, StringComparer.Create(Turkish, false))
            .Select(c => new CountryDto(c.Code, c.Iso3, c.NumericCode, c.NameTr, c.NameEn, c.SortOrder, c.IsActive))
            .ToList();
    }
}
