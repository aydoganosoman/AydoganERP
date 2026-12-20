namespace Finance.Domain.Entities;

/// <summary>The code lists an export (IHRACAT) invoice takes its delivery terms from.</summary>
public static class ExportTerms
{
    /// <summary>Incoterms, with DAT kept beside its successor DPU.</summary>
    public static readonly IReadOnlySet<string> Incoterms = new HashSet<string>(StringComparer.Ordinal)
        { "CFR", "CIF", "CIP", "CPT", "DAP", "DAT", "DDP", "DPU", "EXW", "FAS", "FCA", "FOB" };

    /// <summary>UN/ECE Rec 19 modes of transport: 1 sea, 2 rail, 3 road, 4 air, 5 post, 6 multimodal, 7 fixed, 8 inland water.</summary>
    public static readonly IReadOnlySet<string> TransportModes = new HashSet<string>(StringComparer.Ordinal)
        { "1", "2", "3", "4", "5", "6", "7", "8" };

    /// <summary>A GTİP (customs tariff) number is 12 digits; it is often written with dots.</summary>
    public const int CustomsCodeLength = 12;

    public static string? NormalizeCustomsCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Replace(".", "").Replace(" ", "");

    public static bool IsCustomsCode(string code) => code.Length == CustomsCodeLength && code.All(char.IsAsciiDigit);
}
