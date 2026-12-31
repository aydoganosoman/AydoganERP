using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;

namespace SystemReference.Infrastructure.Services;

public class CountryDirectory : ICountryDirectory
{
    private readonly SystemReferenceDbContext _db;

    public CountryDirectory(SystemReferenceDbContext db)
    {
        _db = db;
    }

    public async Task<CountryInfo?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        var normalized = code.Trim().ToUpperInvariant();
        return await _db
            .Countries.AsNoTracking()
            .Where(c => c.Code == normalized)
            .Select(c => new CountryInfo(c.Code, c.Iso3, c.NameTr, c.NameEn))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, CountryInfo>> GetByCodesAsync(
        IEnumerable<string> codes,
        CancellationToken cancellationToken = default
    )
    {
        var normalized = codes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (normalized.Count == 0)
            return new Dictionary<string, CountryInfo>(StringComparer.OrdinalIgnoreCase);

        var items = await _db
            .Countries.AsNoTracking()
            .Where(c => normalized.Contains(c.Code))
            .Select(c => new CountryInfo(c.Code, c.Iso3, c.NameTr, c.NameEn))
            .ToListAsync(cancellationToken);

        return items.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Gs1ResolutionResult> ResolveByBarcodeAsync(
        string? barcode,
        CancellationToken cancellationToken = default
    )
    {
        var prefix = Gs1BarcodeParser.ExtractPrefix(barcode);
        if (prefix is null)
            return new Gs1ResolutionResult(false, null, null, null, null);

        var match = await _db
            .Gs1CountryPrefixes.AsNoTracking()
            .Where(p => p.PrefixStart <= prefix.Value && p.PrefixEnd >= prefix.Value)
            .Select(p => new
            {
                p.CountryCode,
                p.Country.NameTr,
                p.Country.NameEn,
            })
            .FirstOrDefaultAsync(cancellationToken);

        return match is null
            ? new Gs1ResolutionResult(false, prefix, null, null, null)
            : new Gs1ResolutionResult(true, prefix, match.CountryCode, match.NameTr, match.NameEn);
    }
}
