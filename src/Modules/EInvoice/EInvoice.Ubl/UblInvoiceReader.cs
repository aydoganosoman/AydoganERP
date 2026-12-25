using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using EInvoice.Abstractions;
using Finance.Contracts;
using Finance.Contracts.Enums;

namespace EInvoice.Ubl;

/// <summary>
/// Reads a received UBL-TR invoice into what a purchase invoice needs: the seller, the lines and the seller's
/// totals. Throws <see cref="IntegratorRejectedException"/> when the document is not a readable invoice.
/// </summary>
public static class UblInvoiceReader
{
    private static readonly XNamespace Cac = UblInvoiceWriter.Cac;
    private static readonly XNamespace Cbc = UblInvoiceWriter.Cbc;
    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);
    private const string VatCode = "0015";

    public static PurchaseInvoiceDraft Read(byte[] xml)
    {
        XElement invoice;
        try
        {
            // The document comes from outside: no DTDs, so no entity tricks.
            using var reader = XmlReader.Create(new MemoryStream(xml),
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            invoice = XDocument.Load(reader).Root!;
        }
        catch (XmlException exception)
        {
            throw new IntegratorRejectedException($"Gelen fatura okunabilir bir XML değil: {exception.Message}");
        }

        if (invoice.Name != UblInvoiceWriter.Invoice + "Invoice")
        {
            throw new IntegratorRejectedException("Gelen belge bir UBL fatura değil.");
        }

        var currency = Text(invoice, Cbc + "DocumentCurrencyCode") ?? "TRY";
        var profile = Text(invoice, Cbc + "ProfileID");
        var monetary = invoice.Element(Cac + "LegalMonetaryTotal");

        return new PurchaseInvoiceDraft(
            Guid.TryParse(Text(invoice, Cbc + "UUID"), out var ettn) ? ettn : throw Unreadable("UUID"),
            Text(invoice, Cbc + "ID") ?? throw Unreadable("ID"),
            profile == "EARSIVFATURA" ? EDocumentKind.EArchive : EDocumentKind.EInvoice,
            Scenario(profile),
            Kind(Text(invoice, Cbc + "InvoiceTypeCode")),
            IssueDate(invoice),
            currency.ToUpperInvariant(),
            Number(invoice.Element(Cac + "PricingExchangeRate")?.Element(Cbc + "CalculationRate")?.Value) ?? 1,
            Party(invoice.Element(Cac + "AccountingSupplierParty")?.Element(Cac + "Party") ?? throw Unreadable("AccountingSupplierParty")),
            Notes(invoice),
            invoice.Element(Cac + "BillingReference")?.Element(Cac + "InvoiceDocumentReference") is { } reference
                ? Text(reference, Cbc + "ID")
                : null,
            invoice.Element(Cac + "BillingReference")?.Element(Cac + "InvoiceDocumentReference")?.Element(Cbc + "IssueDate")?.Value is { } returnDate
                ? DateTime.SpecifyKind(DateTime.ParseExact(returnDate, "yyyy-MM-dd", CultureInfo.InvariantCulture) - TurkeyOffset, DateTimeKind.Utc)
                : null,
            Number(monetary?.Element(Cbc + "TaxExclusiveAmount")?.Value) ?? 0,
            Number(invoice.Element(Cac + "TaxTotal")?.Element(Cbc + "TaxAmount")?.Value) ?? 0,
            Number(monetary?.Element(Cbc + "PayableAmount")?.Value) ?? throw Unreadable("PayableAmount"),
            invoice.Elements(Cac + "InvoiceLine").Select(Line).ToList());
    }

    private static IntegratorRejectedException Unreadable(string element) =>
        new($"Gelen faturada okunabilir bir {element} yok.");

    private static string? Text(XElement parent, XName name) =>
        parent.Element(name)?.Value is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static decimal? Number(string? value) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>GİB dates are Turkey's; a missing time is taken as midday so the date survives the conversion.</summary>
    private static DateTime IssueDate(XElement invoice)
    {
        var date = DateTime.ParseExact(Text(invoice, Cbc + "IssueDate") ?? throw Unreadable("IssueDate"), "yyyy-MM-dd",
            CultureInfo.InvariantCulture);
        var time = TimeSpan.TryParse(Text(invoice, Cbc + "IssueTime")?.Split('.', '+', 'Z')[0], CultureInfo.InvariantCulture, out var t)
            ? t
            : TimeSpan.FromHours(12);
        return DateTime.SpecifyKind(date + time - TurkeyOffset, DateTimeKind.Utc);
    }

    private static DocumentScenario? Scenario(string? profile) => profile switch
    {
        "TEMELFATURA" => DocumentScenario.Basic,
        "TICARIFATURA" => DocumentScenario.Commercial,
        "YOLCUBERABERFATURA" => DocumentScenario.PassengerAccompanied,
        "IHRACAT" => DocumentScenario.Export,
        "KAMU" => DocumentScenario.Public,
        "EARSIVFATURA" => DocumentScenario.EArchive,
        // Other profiles (HKS, ENERJI, ...) have no scenario of ours; the purchase invoice is kept as a draft.
        _ => null
    };

    private static DocumentInvoiceKind Kind(string? code) => code switch
    {
        "IADE" => DocumentInvoiceKind.Return,
        "TEVKIFAT" or "TEVKIFATIADE" => DocumentInvoiceKind.Withholding,
        "ISTISNA" => DocumentInvoiceKind.Exception,
        "OZELMATRAH" => DocumentInvoiceKind.SpecialBase,
        "IHRACKAYITLI" => DocumentInvoiceKind.ExportRegistered,
        _ => DocumentInvoiceKind.Sale
    };

    private static string? Notes(XElement invoice)
    {
        // The seller's own amount in words says nothing the totals do not.
        var notes = invoice.Elements(Cbc + "Note").Select(n => n.Value.Trim())
            .Where(n => n.Length > 0 && !n.StartsWith("YALNIZ", StringComparison.OrdinalIgnoreCase))
            .ToList();
        return notes.Count == 0 ? null : string.Join("\n", notes);
    }

    private static InvoiceDocumentParty Party(XElement party)
    {
        var ids = party.Elements(Cac + "PartyIdentification").Select(i => i.Element(Cbc + "ID"))
            .Where(i => i is not null)
            .ToDictionary(i => i!.Attribute("schemeID")?.Value ?? "", i => i!.Value.Trim(), StringComparer.OrdinalIgnoreCase);
        var taxNumber = ids.GetValueOrDefault("VKN") ?? ids.GetValueOrDefault("TCKN") ?? "";

        var person = party.Element(Cac + "Person");
        var name = party.Element(Cac + "PartyName")?.Element(Cbc + "Name")?.Value.Trim()
                   ?? string.Join(" ", new[] { person?.Element(Cbc + "FirstName")?.Value, person?.Element(Cbc + "FamilyName")?.Value }
                       .Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()));

        var address = party.Element(Cac + "PostalAddress");
        var street = address is null
            ? null
            : string.Join(" ", new[] { Text(address, Cbc + "StreetName"), Text(address, Cbc + "BuildingNumber") }.Where(p => p is not null));
        var contact = party.Element(Cac + "Contact");

        return new InvoiceDocumentParty(
            taxNumber,
            name,
            party.Element(Cac + "PartyTaxScheme")?.Element(Cac + "TaxScheme")?.Element(Cbc + "Name")?.Value.Trim(),
            address?.Element(Cac + "Country")?.Element(Cbc + "Name")?.Value.Trim() ?? "Türkiye",
            address is null ? "" : Text(address, Cbc + "CityName") ?? "",
            address is null ? "" : Text(address, Cbc + "CitySubdivisionName") ?? "",
            string.IsNullOrWhiteSpace(street) ? null : street,
            contact is null ? null : Text(contact, Cbc + "ElectronicMail"),
            contact is null ? null : Text(contact, Cbc + "Telephone"),
            null);
    }

    private static PurchaseInvoiceLine Line(XElement line)
    {
        var quantityElement = line.Element(Cbc + "InvoicedQuantity");
        var quantity = Number(quantityElement?.Value) ?? 0;
        var price = Number(line.Element(Cac + "Price")?.Element(Cbc + "PriceAmount")?.Value) ?? 0;

        // A discount is given as a factor, or only as an amount of its base.
        var discount = line.Elements(Cac + "AllowanceCharge")
            .FirstOrDefault(a => a.Element(Cbc + "ChargeIndicator")?.Value.Trim() == "false");
        var rate = 0m;
        if (discount is not null)
        {
            if (Number(discount.Element(Cbc + "MultiplierFactorNumeric")?.Value) is { } factor)
            {
                rate = factor * 100;
            }
            else if (Number(discount.Element(Cbc + "Amount")?.Value) is { } amount
                     && (Number(discount.Element(Cbc + "BaseAmount")?.Value) ?? quantity * price) is var baseAmount and > 0)
            {
                // Finance keeps two decimals; if that misses the amount, the totals check keeps the invoice a draft.
                rate = Math.Round(amount / baseAmount * 100, 2);
            }
        }

        var vat = line.Element(Cac + "TaxTotal")?.Elements(Cac + "TaxSubtotal")
            .FirstOrDefault(s => s.Element(Cac + "TaxCategory")?.Element(Cac + "TaxScheme")?.Element(Cbc + "TaxTypeCode")?.Value == VatCode);
        var vatCategory = vat?.Element(Cac + "TaxCategory");
        var withholding = line.Element(Cac + "WithholdingTaxTotal")?.Element(Cac + "TaxSubtotal");

        var item = line.Element(Cac + "Item");
        return new PurchaseInvoiceLine(
            (item is null ? null : Text(item, Cbc + "Name")) ?? "",
            item?.Element(Cac + "SellersItemIdentification") is { } sellers ? Text(sellers, Cbc + "ID") : null,
            quantityElement?.Attribute("unitCode")?.Value ?? "C62",
            quantity,
            price,
            rate,
            Number(vat?.Element(Cbc + "Percent")?.Value) ?? 0,
            vatCategory is null ? null : Text(vatCategory, Cbc + "TaxExemptionReasonCode"),
            vatCategory is null ? null : Text(vatCategory, Cbc + "TaxExemptionReason"),
            withholding?.Element(Cac + "TaxCategory")?.Element(Cac + "TaxScheme")?.Element(Cbc + "TaxTypeCode")?.Value.Trim(),
            Number(withholding?.Element(Cbc + "Percent")?.Value));
    }
}
