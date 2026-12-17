using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data.Seed;

/// <summary>Units of measure offered on product cards and document lines (UN/ECE Recommendation 20 codes used by GİB).</summary>
public static class UnitCodeSeed
{
    private static readonly (string Code, string Name)[] Units =
    [
        ("C62", "Adet"),
        ("NIU", "Adet (Unit)"),
        ("KGM", "Kilogram"),
        ("GRM", "Gram"),
        ("MGM", "Miligram"),
        ("TNE", "Ton"),
        ("LTR", "Litre"),
        ("MLT", "Mililitre"),
        ("MTR", "Metre"),
        ("CMT", "Santimetre"),
        ("MMT", "Milimetre"),
        ("KMT", "Kilometre"),
        ("MTK", "Metrekare"),
        ("MTQ", "Metreküp"),
        ("KWH", "Kilowatt saat"),
        ("SET", "Set"),
        ("PA", "Paket"),
        ("BX", "Kutu"),
        ("PR", "Çift"),
        ("D62", "Saniye"),
        ("D61", "Dakika"),
        ("HUR", "Saat"),
        ("DAY", "Gün"),
        ("WEE", "Hafta"),
        ("MON", "Ay"),
        ("ANN", "Yıl"),
    ];

    public static IEnumerable<UnitCode> All() => Units.Select((u, i) => new UnitCode(u.Code, u.Name, (i + 1) * 10));
}
