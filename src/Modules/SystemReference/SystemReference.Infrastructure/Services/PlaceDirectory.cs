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
            : await _db.Cities.AsNoTracking().Where(c => c.Id == cityId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken);
        var district = districtId is null
            ? null
            : await _db.Districts.AsNoTracking().Where(d => d.Id == districtId).Select(d => d.Name).FirstOrDefaultAsync(cancellationToken);
        return new PlaceNames(city, district);
    }
}
