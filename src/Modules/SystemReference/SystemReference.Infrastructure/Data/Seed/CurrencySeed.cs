using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data.Seed;

/// <summary>
/// ISO 4217 currencies covering TCMB daily exchange rates and major global/regional trade partners.
/// Common currencies come first; additional ISO 4217 codes can be added the same way.
/// </summary>
public static class CurrencySeed
{
    private static readonly (string Code, string Name, string Symbol)[] Currencies =
    [
        ("TRY", "Türk Lirası", "₺"),
        ("USD", "ABD Doları", "$"),
        ("EUR", "Euro", "€"),
        ("GBP", "İngiliz Sterlini", "£"),
        ("CHF", "İsviçre Frangı", "CHF"),
        ("CAD", "Kanada Doları", "C$"),
        ("AUD", "Avustralya Doları", "A$"),
        ("JPY", "Japon Yeni", "¥"),
        ("DKK", "Danimarka Kronu", "kr"),
        ("SEK", "İsveç Kronu", "kr"),
        ("NOK", "Norveç Kronu", "kr"),
        ("SAR", "Suudi Arabistan Riyali", "﷼"),
        ("AED", "BAE Dirhemi", "د.إ"),
        ("KWD", "Kuveyt Dinarı", "KD"),
        ("QAR", "Katar Riyali", "QR"),
        ("CNY", "Çin Yuanı", "¥"),
        ("RUB", "Rus Rublesi", "₽"),
        ("BGN", "Bulgar Levası", "лв"),
        ("RON", "Rumen Leyi", "lei"),
        ("AZN", "Azerbaycan Manatı", "₼"),
        ("PLN", "Polonya Zlotisi", "zł"),
        ("CZK", "Çek Korunası", "Kč"),
        ("HUF", "Macar Forinti", "Ft"),
        ("KRW", "Güney Kore Wonu", "₩"),
        ("BHD", "Bahreyn Dinarı", "BD"),
        ("OMR", "Umman Riyali", "OMR"),
        ("JOD", "Ürdün Dinarı", "JD"),
        ("ILS", "İsrail Şekeli", "₪"),
        ("INR", "Hindistan Rupisi", "₹"),
        ("PKR", "Pakistan Rupisi", "₨"),
        ("IRR", "İran Riyali", "﷼"),
        ("BRL", "Brezilya Reali", "R$"),
        ("MXN", "Meksika Pesosu", "MX$"),
        ("ZAR", "Güney Afrika Randı", "R"),
        ("SGD", "Singapur Doları", "S$"),
        ("HKD", "Hong Kong Doları", "HK$"),
        ("NZD", "Yeni Zelanda Doları", "NZ$"),
        ("THB", "Tayland Bahtı", "฿"),
        ("MYR", "Malezya Ringgiti", "RM"),
        ("IDR", "Endonezya Rupiahı", "Rp"),
        ("UAH", "Ukrayna Grivnası", "₴"),
        ("GEL", "Gürcistan Larisi", "₾"),
        ("KZT", "Kazakistan Tengesi", "₸"),
        ("UZS", "Özbekistan Somu", "so'm"),
        ("EGP", "Mısır Lirası", "E£"),
    ];

    public static IEnumerable<Currency> All() =>
        Currencies.Select((c, i) => new Currency(c.Code, c.Name, c.Symbol, (i + 1) * 10));
}
