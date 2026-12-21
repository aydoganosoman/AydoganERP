using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.Places.Dtos;

namespace SystemReference.Application.Features.Places.Queries.ListCities;

public class ListCitiesQueryHandler : IQueryHandler<ListCitiesQuery, IReadOnlyList<CityDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListCitiesQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CityDto>> Handle(ListCitiesQuery request, CancellationToken cancellationToken) =>
        await _db.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CityDto(c.Id, c.Name, c.PlateCode))
            .ToListAsync(cancellationToken);
}
