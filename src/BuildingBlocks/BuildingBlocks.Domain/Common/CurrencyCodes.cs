using System.Text.RegularExpressions;

namespace BuildingBlocks.Domain.Common;

/// <summary>ISO 4217 three-letter alphabetic currency code helpers (TRY, USD, EUR, ...).</summary>
public static partial class CurrencyCodes
{
    public const string Default = "TRY";
    public const int Length = 3;

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && IsoPattern().IsMatch(value.Trim().ToUpperInvariant());

    public static string Normalize(string? value)
    {
        var code = value?.Trim().ToUpperInvariant() ?? string.Empty;
        Guard.Against(!IsoPattern().IsMatch(code), "Para birimi 3 harfli ISO 4217 kodu olmalı (örn. TRY, USD, EUR).");
        return code;
    }

    public static string NormalizeOrDefault(string? value) =>
        string.IsNullOrWhiteSpace(value) ? Default : Normalize(value);

    public static bool IsLocal(string? value) =>
        string.Equals(value?.Trim(), Default, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex("^[A-Z]{3}$")]
    private static partial Regex IsoPattern();
}
