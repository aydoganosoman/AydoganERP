using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;

namespace EInvoice.Ubl;

/// <summary>A received despatch advice's lines, as the receiver answers them.</summary>
public record ReceivedDespatchLine(string LineId, string ItemName, string? ItemCode, decimal Quantity, string UnitCode);

public record ReceivedDespatch(Guid Ettn, string DocumentNumber, IReadOnlyList<ReceivedDespatchLine> Lines);

/// <summary>Reads what a receipt advice needs from a UBL-TR DespatchAdvice.</summary>
public static class UblDespatchReader
{
    private static readonly XNamespace Root = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    public static ReceivedDespatch Read(byte[] xml)
    {
        XDocument document;
        try
        {
            using var stream = new MemoryStream(xml);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            document = XDocument.Load(reader);
        }
        catch (XmlException exception)
        {
            throw new IntegratorRejectedException($"The integrator gave XML that cannot be read: {exception.Message}");
        }

        var despatch = document.Root is { } root && root.Name == Root + "DespatchAdvice"
            ? root
            : document.Descendants(Root + "DespatchAdvice").FirstOrDefault()
              ?? throw new IntegratorRejectedException("The integrator's XML holds no despatch advice.");

        if (!Guid.TryParse(despatch.Element(Cbc + "UUID")?.Value, out var ettn))
        {
            throw new IntegratorRejectedException("The despatch advice has no valid UUID.");
        }

        var lines = despatch.Elements(Cac + "DespatchLine").Select((line, index) =>
        {
            var quantity = line.Element(Cbc + "DeliveredQuantity");
            var item = line.Element(Cac + "Item");
            return new ReceivedDespatchLine(
                line.Element(Cbc + "ID")?.Value.Trim() is { Length: > 0 } id ? id : (index + 1).ToString(CultureInfo.InvariantCulture),
                item?.Element(Cbc + "Name")?.Value.Trim() ?? "",
                item?.Element(Cac + "SellersItemIdentification")?.Element(Cbc + "ID")?.Value.Trim(),
                decimal.TryParse(quantity?.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var q) ? q : 0,
                quantity?.Attribute("unitCode")?.Value ?? "C62");
        }).ToList();

        return new ReceivedDespatch(ettn, despatch.Element(Cbc + "ID")?.Value.Trim() ?? "", lines);
    }
}
