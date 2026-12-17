namespace EInvoice.Ubl;

/// <summary>
/// The payable amount in Turkish words, as printed under the totals: "YALNIZ #Bin İki Yüz Türk Lirası Elli Kuruş#".
/// Words are written apart and "Bir Bin" is said "Bin", as on Turkish invoices.
/// </summary>
public static class AmountInWords
{
    private static readonly string[] Ones = ["", "Bir", "İki", "Üç", "Dört", "Beş", "Altı", "Yedi", "Sekiz", "Dokuz"];
    private static readonly string[] Tens = ["", "On", "Yirmi", "Otuz", "Kırk", "Elli", "Altmış", "Yetmiş", "Seksen", "Doksan"];
    private static readonly string[] Thousands = ["", "Bin", "Milyon", "Milyar", "Trilyon", "Katrilyon"];

    /// <summary>Main and fractional unit names; an unknown currency is named by its code.</summary>
    private static readonly Dictionary<string, (string Main, string Fraction)> Currencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TRY"] = ("Türk Lirası", "Kuruş"),
        ["USD"] = ("ABD Doları", "Sent"),
        ["EUR"] = ("Avro", "Sent"),
        ["GBP"] = ("İngiliz Sterlini", "Peni"),
        ["CHF"] = ("İsviçre Frangı", "Santim")
    };

    public static string Note(decimal amount, string currencyCode) => $"YALNIZ #{Words(amount, currencyCode)}#";

    public static string Words(decimal amount, string currencyCode)
    {
        var (main, fraction) = Currencies.TryGetValue(currencyCode, out var names)
            ? names
            : (currencyCode.ToUpperInvariant(), "");

        var rounded = Math.Round(Math.Abs(amount), 2, MidpointRounding.AwayFromZero);
        var whole = decimal.Truncate(rounded);
        var cents = (int)((rounded - whole) * 100);

        var parts = new List<string>();
        if (amount < 0)
        {
            parts.Add("Eksi");
        }
        parts.Add(whole == 0 ? "Sıfır" : Integer(whole));
        parts.Add(main);
        if (cents > 0)
        {
            parts.Add(TwoDigits(cents));
            if (fraction.Length > 0)
            {
                parts.Add(fraction);
            }
        }

        return string.Join(" ", parts);
    }

    private static string Integer(decimal value)
    {
        var groups = new List<string>();
        for (var index = 0; value > 0; index++, value = decimal.Truncate(value / 1000))
        {
            var group = (int)(value % 1000);
            if (group == 0)
            {
                continue;
            }

            if (index >= Thousands.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The amount is too large to write in words.");
            }

            var words = index == 1 && group == 1 ? "" : ThreeDigits(group);
            groups.Insert(0, string.Join(" ", new[] { words, Thousands[index] }.Where(w => w.Length > 0)));
        }

        return string.Join(" ", groups);
    }

    private static string ThreeDigits(int value)
    {
        var hundreds = value / 100;
        var rest = TwoDigits(value % 100);
        var head = hundreds switch { 0 => "", 1 => "Yüz", _ => $"{Ones[hundreds]} Yüz" };
        return string.Join(" ", new[] { head, rest }.Where(w => w.Length > 0));
    }

    private static string TwoDigits(int value) =>
        string.Join(" ", new[] { Tens[value / 10], Ones[value % 10] }.Where(w => w.Length > 0));
}
