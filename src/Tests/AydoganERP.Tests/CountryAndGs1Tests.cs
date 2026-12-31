using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Domain.Entities;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;
using SystemReference.Infrastructure.Services;

namespace AydoganERP.Tests;

public class CountryAndGs1Tests
{
    [Theory]
    [InlineData("8690000000001", 869)]
    [InlineData("8681234567890", 868)]
    [InlineData("4006381333931", 400)]
    [InlineData("6901234567890", 690)]
    [InlineData("8690 1234", 869)]
    [InlineData("869-0123-456789", 869)]
    [InlineData("012345678905", 1)]
    [InlineData("799999999999", 79)]
    [InlineData("18690000000008", 869)]
    [InlineData("00400638133393", 40)]
    [InlineData(" 2001234567890 ", 200)]
    [InlineData("9780132350884", 978)]
    public void Gs1BarcodeParser_ExtractsExpectedPrefix(string barcode, int expected)
    {
        Assert.Equal(expected, Gs1BarcodeParser.ExtractPrefix(barcode));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("123456789012345")]
    [InlineData("869ABC4567890")]
    [InlineData("٨٦٩٠٠٠٠٠٠٠٠٠١")]
    public void Gs1BarcodeParser_RejectsInvalidBarcodes(string? barcode)
    {
        Assert.Null(Gs1BarcodeParser.ExtractPrefix(barcode));
    }

    [Fact]
    public void CountrySeed_HasUniqueCodesIso3AndNumericCodes_WithTurkeyFirst()
    {
        var countries = CountrySeed.All().ToList();

        Assert.NotEmpty(countries);
        Assert.Equal("TR", countries[0].Code);
        Assert.Equal(10, countries[0].SortOrder);

        Assert.Equal(countries.Count, countries.Select(c => c.Code).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(countries.Count, countries.Select(c => c.Iso3).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(countries.Count, countries.Select(c => c.NumericCode).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Gs1CountryPrefixSeed_ReferencesValidCountries_HasNoOverlaps_AndExcludesNonGeographicRanges()
    {
        var countryCodes = CountrySeed.All().Select(c => c.Code).ToHashSet(StringComparer.Ordinal);
        var prefixes = Gs1CountryPrefixSeed.All().OrderBy(p => p.PrefixStart).ToList();

        Assert.NotEmpty(prefixes);

        foreach (var prefix in prefixes)
        {
            Assert.Contains(prefix.CountryCode, countryCodes);
            Assert.InRange(prefix.PrefixStart, 0, 999);
            Assert.InRange(prefix.PrefixEnd, prefix.PrefixStart, 999);
        }

        for (var i = 1; i < prefixes.Count; i++)
        {
            Assert.True(
                prefixes[i].PrefixStart > prefixes[i - 1].PrefixEnd,
                $"Overlapping GS1 range: {prefixes[i - 1].PrefixStart}-{prefixes[i - 1].PrefixEnd} and {prefixes[i].PrefixStart}-{prefixes[i].PrefixEnd}"
            );
        }

        int[] excluded = [20, 29, 40, 49, 50, 59, 200, 250, 299, 950, 952, 977, 978, 979, 980, 999];
        foreach (var code in excluded)
        {
            Assert.DoesNotContain(prefixes, p => p.PrefixStart <= code && p.PrefixEnd >= code);
        }
    }

    [Theory]
    [InlineData("8690000000001", true, 869, "TR")]
    [InlineData("8681234567890", true, 868, "TR")]
    [InlineData("4006381333931", true, 400, "DE")]
    [InlineData("6901234567890", true, 690, "CN")]
    [InlineData("012345678905", true, 1, "US")]
    [InlineData("2001234567890", false, 200, null)]
    [InlineData("9780132350884", false, 978, null)]
    [InlineData("invalid", false, null, null)]
    public async Task CountryDirectory_ResolvesBarcodeAccurately(
        string barcode,
        bool expectedMatched,
        int? expectedPrefix,
        string? expectedCountryCode
    )
    {
        using var db = CreateSeededInMemoryDb();
        var directory = new CountryDirectory(db);

        var result = await directory.ResolveByBarcodeAsync(barcode);

        Assert.Equal(expectedMatched, result.Matched);
        Assert.Equal(expectedPrefix, result.Prefix);
        Assert.Equal(expectedCountryCode, result.CountryCode);
        if (expectedMatched)
        {
            Assert.False(string.IsNullOrWhiteSpace(result.CountryNameTr));
            Assert.False(string.IsNullOrWhiteSpace(result.CountryNameEn));
        }
        else
        {
            Assert.Null(result.CountryNameTr);
            Assert.Null(result.CountryNameEn);
        }
    }

    [Fact]
    public void CountryAndGs1Prefix_EnforceConstructorGuards()
    {
        Assert.Throws<ArgumentException>(() => new Country("T", "TUR", "792", "Türkiye", "Turkey", 10));
        Assert.Throws<ArgumentException>(() => new Country("TR", "TU", "792", "Türkiye", "Turkey", 10));
        Assert.Throws<ArgumentException>(() => new Country("TR", "TUR", "79A", "Türkiye", "Turkey", 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Gs1CountryPrefix(-1, 10, "TR"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Gs1CountryPrefix(10, 1000, "TR"));
        Assert.Throws<ArgumentException>(() => new Gs1CountryPrefix(50, 40, "TR"));
        Assert.Throws<ArgumentException>(() => new Gs1CountryPrefix(868, 869, "TUR"));
    }

    private static SystemReferenceDbContext CreateSeededInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<SystemReferenceDbContext>()
            .UseInMemoryDatabase($"system-ref-countries-{Guid.NewGuid()}")
            .Options;
        var db = new SystemReferenceDbContext(options);
        db.Countries.AddRange(CountrySeed.All());
        db.Gs1CountryPrefixes.AddRange(Gs1CountryPrefixSeed.All());
        db.SaveChanges();
        return db;
    }
}
