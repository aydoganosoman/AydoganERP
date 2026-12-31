namespace SystemReference.Contracts;

/// <summary>Result of resolving a GS1 barcode's 3-digit prefix to a country.</summary>
public sealed record Gs1ResolutionResult(
    bool Matched,
    int? Prefix,
    string? CountryCode,
    string? CountryNameTr,
    string? CountryNameEn
);
