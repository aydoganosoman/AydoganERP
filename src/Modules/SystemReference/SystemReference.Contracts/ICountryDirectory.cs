namespace SystemReference.Contracts;

/// <summary>Read access to the ISO 3166-1 country list and GS1 barcode prefix resolution.</summary>
public interface ICountryDirectory
{
    Task<CountryInfo?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, CountryInfo>> GetByCodesAsync(
        IEnumerable<string> codes,
        CancellationToken cancellationToken = default
    );

    Task<Gs1ResolutionResult> ResolveByBarcodeAsync(string? barcode, CancellationToken cancellationToken = default);
}
