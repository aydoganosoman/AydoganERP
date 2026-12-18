using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;

namespace SystemReference.Infrastructure.Services;

public class PlaceDirectory : IPlaceDirectory
{
    private readonly SystemReferenceDbContext _db;

    public PlaceDirectory(SystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<PlaceNames> GetNamesAsync(Guid? cityId, Guid? districtId, CancellationToken cancellationToken = default)
    {
        var city = cityId is null
            ? null
            : await _db
                .Cities.AsNoTracking()
                .Where(c => c.Id == cityId)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
        var district = districtId is null
            ? null
            : await _db
                .Districts.AsNoTracking()
                .Where(d => d.Id == districtId)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken);
        return new PlaceNames(city, district);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetPlaceNamesAsync(
        IEnumerable<Guid> placeIds,
        CancellationToken cancellationToken = default
    )
    {
        var ids = placeIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var names = await _db
            .Cities.AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var districts = await _db
            .Districts.AsNoTracking()
            .Where(d => ids.Contains(d.Id))
            .Select(d => new { d.Id, d.Name })
            .ToListAsync(cancellationToken);
        foreach (var district in districts)
        {
            names.TryAdd(district.Id, district.Name);
        }

        return names;
    }
}
