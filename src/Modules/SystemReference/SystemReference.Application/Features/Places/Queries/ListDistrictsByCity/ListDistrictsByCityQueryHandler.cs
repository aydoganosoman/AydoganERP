using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;
using SystemReference.Application.Abstractions;
using SystemReference.Application.Features.Places.Dtos;

namespace SystemReference.Application.Features.Places.Queries.ListDistrictsByCity;

public class ListDistrictsByCityQueryHandler : IQueryHandler<ListDistrictsByCityQuery, IReadOnlyList<DistrictDto>>
{
    private readonly ISystemReferenceDbContext _db;

    public ListDistrictsByCityQueryHandler(ISystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DistrictDto>> Handle(ListDistrictsByCityQuery request, CancellationToken cancellationToken) =>
        await _db.Districts
            .AsNoTracking()
            .Where(d => d.CityId == request.CityId)
            .OrderBy(d => d.Name)
            .Select(d => new DistrictDto(d.Id, d.CityId, d.Name))
            .ToListAsync(cancellationToken);
}
