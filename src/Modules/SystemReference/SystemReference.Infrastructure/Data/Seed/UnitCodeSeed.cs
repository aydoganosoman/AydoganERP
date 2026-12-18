using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data.Seed;

/// <summary>
/// Units of measure offered on product cards and document lines (UN/ECE Recommendation 20 codes used by GİB). The common
/// ones come first; then GİB's own "Ölçü Birim Kodları Listesi" (UBL-TR Kod Listeleri V1.43, July 2026). Every code is in
/// the UnitCodeList of GİB's e-Fatura package; other codes of that list can be added the same way.
/// </summary>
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
        ("B32", "Kg-metre kare"),
        ("CCT", "Ton başına taşıma kapasitesi"),
        ("D30", "Brüt kalori değeri"),
        ("D40", "Bin litre"),
        ("GFI", "Fisil izotop gramı"),
        ("GT", "Gross ton"),
        ("CEN", "Yüz adet"),
        ("KPO", "Kilogram potasyum oksit"),
        ("MND", "Kurutulmuş net ağırlıklı kilogramı"),
        ("3I", "Kilogram-adet"),
        ("KFO", "Difosfor pentaoksit kilogramı"),
        ("KHY", "Hidrojen peroksit kilogramı"),
        ("KMA", "Metil aminlerin kilogramı"),
        ("KNI", "Azotun kilogramı"),
        ("KPH", "Kilogram potasyum hidroksit"),
        ("KSD", "%90 kuru ürün kilogramı"),
        ("KSH", "Sodyum hidroksit kilogramı"),
        ("KUR", "Uranyum kilogramı"),
        ("D32", "Terawatt saat"),
        ("GWH", "Gigawatt saat"),
        ("MWH", "Megawatt saat (1000 kW.h)"),
        ("KWT", "Kilowatt"),
        ("LPA", "Saf alkol litresi"),
        ("DMK", "Desimetre kare"),
        ("NCL", "Hücre adedi"),
        ("CTM", "Karat"),
        ("SM3", "Standart metreküp"),
        ("R9", "Bin metre küp"),
        ("T3", "Bin adet"),
    ];

    public static IEnumerable<UnitCode> All() => Units.Select((u, i) => new UnitCode(u.Code, u.Name, (i + 1) * 10));
}
