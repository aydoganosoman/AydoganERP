namespace SystemReference.Contracts;

/// <summary>Basic ISO 3166-1 country reference data exposed to other modules.</summary>
public sealed record CountryInfo(string Code, string Iso3, string NameTr, string NameEn);
