namespace SystemReference.Application.Features.Countries.Queries.ListCountries;

public sealed record CountryDto(
    string Code,
    string Iso3,
    string NumericCode,
    string NameTr,
    string NameEn,
    int SortOrder,
    bool IsActive
);
