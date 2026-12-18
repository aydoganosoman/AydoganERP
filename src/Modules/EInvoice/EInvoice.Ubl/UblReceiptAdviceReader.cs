using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;

namespace EInvoice.Ubl;

/// <summary>Reads a receiver's answer to a despatch from its UBL-TR ReceiptAdvice.</summary>
public static class UblReceiptAdviceReader
{
    private static readonly XNamespace Root = "urn:oasis:names:specification:ubl:schema:xsd:ReceiptAdvice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Turkey has kept UTC+3 all year since 2016; UBL-TR dates and times are local.</summary>
    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    public static DespatchAnswer Read(byte[] xml)
    {
        XDocument document;
        try
        {
            using var stream = new MemoryStream(xml);
            using var reader = XmlReader.Create(
                stream,
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }
            );
            document = XDocument.Load(reader);
        }
        catch (XmlException exception)
        {
            throw new IntegratorRejectedException($"Entegratörün verdiği XML okunamıyor: {exception.Message}");
        }

        var advice =
            document.Root is { } root && root.Name == Root + "ReceiptAdvice"
                ? root
                : document.Descendants(Root + "ReceiptAdvice").FirstOrDefault()
                    ?? throw new IntegratorRejectedException("Entegratörün XML'inde irsaliye yanıtı yok.");

        var delivery = advice.Element(Cac + "Shipment")?.Element(Cac + "Delivery");
        var notes = advice.Elements(Cbc + "Note").Select(n => n.Value.Trim()).Where(n => n.Length > 0).ToList();

        var lines = advice
            .Elements(Cac + "ReceiptLine")
            .Select(
                (line, index) =>
                {
                    var received = line.Element(Cbc + "ReceivedQuantity");
                    return new DespatchAnswerLine(
                        line.Element(Cac + "DespatchLineReference")?.Element(Cbc + "LineID")?.Value.Trim()
                            is { Length: > 0 } lineId
                            ? lineId
                            : line.Element(Cbc + "ID")?.Value.Trim() ?? (index + 1).ToString(CultureInfo.InvariantCulture),
                        line.Element(Cac + "Item")?.Element(Cbc + "Name")?.Value.Trim() ?? "",
                        received?.Attribute("unitCode")?.Value
                            ?? line.Elements()
                                .FirstOrDefault(e => e.Attribute("unitCode") is not null)
                                ?.Attribute("unitCode")
                                ?.Value
                            ?? "C62",
                        Quantity(received),
                        Quantity(line.Element(Cbc + "RejectedQuantity")),
                        Quantity(line.Element(Cbc + "ShortQuantity")),
                        Quantity(line.Element(Cbc + "OversupplyQuantity")),
                        line.Element(Cbc + "RejectReason")?.Value.Trim() is { Length: > 0 } reason ? reason : null
                    );
                }
            )
            .ToList();

        return new DespatchAnswer(
            advice.Element(Cbc + "ID")?.Value.Trim() is { Length: > 0 } number ? number : null,
            Guid.TryParse(advice.Element(Cbc + "UUID")?.Value, out var ettn) ? ettn : null,
            LocalToUtc(advice.Element(Cbc + "IssueDate")?.Value, advice.Element(Cbc + "IssueTime")?.Value) ?? DateTime.MinValue,
            LocalToUtc(
                delivery?.Element(Cbc + "ActualDeliveryDate")?.Value,
                delivery?.Element(Cbc + "ActualDeliveryTime")?.Value
            ),
            notes.Count == 0 ? null : string.Join("\n", notes),
            lines
        );
    }

    private static decimal Quantity(XElement? element) =>
        decimal.TryParse(element?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static DateTime? LocalToUtc(string? date, string? time)
    {
        if (!DateOnly.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
        {
            return null;
        }

        // A time may carry fractions or a zone; its first eight characters are hh:mm:ss.
        var clock =
            time is { Length: >= 8 } && TimeOnly.TryParse(time[..8], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? t
                : TimeOnly.MinValue;
        return DateTime.SpecifyKind(day.ToDateTime(clock) - TurkeyOffset, DateTimeKind.Utc);
    }
}
