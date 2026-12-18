namespace SystemReference.Contracts;

/// <summary>Names of a city and district, null where the id is missing or unknown.</summary>
public record PlaceNames(string? City, string? District);

/// <summary>Read access to the city and district list for modules that store only the ids.</summary>
public interface IPlaceDirectory
{
    Task<PlaceNames> GetNamesAsync(Guid? cityId, Guid? districtId, CancellationToken cancellationToken = default);

    /// <summary>Names of many cities and districts at once, keyed by id; unknown ids are left out.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetPlaceNamesAsync(
        IEnumerable<Guid> placeIds,
        CancellationToken cancellationToken = default
    );
}
