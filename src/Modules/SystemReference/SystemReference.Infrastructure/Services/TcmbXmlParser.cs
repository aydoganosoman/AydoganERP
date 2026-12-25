using System.Globalization;
using System.Xml.Linq;
using BuildingBlocks.Domain.Common;
using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Services;

/// <summary>
/// Parses TCMB daily exchange rate XML (<c>today.xml</c>) into <see cref="ExchangeRate"/> entities.
/// </summary>
public static class TcmbXmlParser
{
    public static (DateOnly RateDate, IReadOnlyList<ExchangeRate> Rates) Parse(string xmlContent, DateTime fetchedAtUtc)
    {
        Guard.Against(string.IsNullOrWhiteSpace(xmlContent), "TCMB XML içeriği boş olamaz.");

        var doc = XDocument.Parse(xmlContent);
        var root = doc.Root ?? throw new DomainException("TCMB XML kök düğümü bulunamadı.");

        var rateDate = ParseRateDate(root);
        var rates = new List<ExchangeRate>();

        foreach (var node in root.Elements("Currency"))
        {
            var codeAttr = node.Attribute("CurrencyCode")?.Value ?? node.Attribute("Kod")?.Value;
            if (string.IsNullOrWhiteSpace(codeAttr))
            {
                continue;
            }

            var code = codeAttr.Trim().ToUpperInvariant();
            if (!CurrencyCodes.IsValid(code))
            {
                continue;
            }

            var unitText = node.Element("Unit")?.Value;
            if (!int.TryParse(unitText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unit) || unit <= 0)
            {
                unit = 1;
            }

            var forexBuying = ParseDecimal(node.Element("ForexBuying")?.Value);
            var forexSelling = ParseDecimal(node.Element("ForexSelling")?.Value);
            var banknoteBuying = ParseDecimal(node.Element("BanknoteBuying")?.Value);
            var banknoteSelling = ParseDecimal(node.Element("BanknoteSelling")?.Value);

            if (forexBuying is null && forexSelling is null && banknoteBuying is null && banknoteSelling is null)
            {
                continue;
            }

            rates.Add(ExchangeRate.Create(
                rateDate,
                code,
                unit,
                forexBuying,
                forexSelling,
                banknoteBuying,
                banknoteSelling,
                ExchangeRate.DefaultSource,
                fetchedAtUtc));
        }

        return (rateDate, rates);
    }

    private static DateOnly ParseRateDate(XElement root)
    {
        var dateAttr = root.Attribute("Date")?.Value;
        if (!string.IsNullOrWhiteSpace(dateAttr)
            && DateOnly.TryParseExact(dateAttr.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var usDate))
        {
            return usDate;
        }

        var tarihAttr = root.Attribute("Tarih")?.Value;
        if (!string.IsNullOrWhiteSpace(tarihAttr)
            && DateOnly.TryParseExact(tarihAttr.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var trDate))
        {
            return trDate;
        }

        throw new DomainException("TCMB XML bülten tarihi okunamadı.");
    }

    private static decimal? ParseDecimal(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var trimmed = raw.Trim();
        return decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}
