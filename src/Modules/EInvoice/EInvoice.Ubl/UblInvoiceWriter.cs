using System.Globalization;
using System.Xml.Linq;
using EInvoice.Abstractions;
using Finance.Contracts;
using Finance.Contracts.Enums;

namespace EInvoice.Ubl;

/// <summary>
/// Writes an issued document as a UBL-TR 1.2 invoice, for integrators that take the invoice itself rather than
/// their own request format. Amounts are written as Finance calculated them, never recalculated. Elements follow
/// the schema's order, because integrators read the invoice with strict serializers that drop anything out of
/// place. The integrator adds the signature and the extensions.
/// </summary>
public static class UblInvoiceWriter
{
    public static readonly XNamespace Invoice = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    public static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    public static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    /// <summary>Turkey has no daylight saving since 2016; GİB dates are local.</summary>
    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    private const string LocalCurrency = "TRY";
    private const string SellerCountry = "Türkiye";
    private const string VatCode = "0015";

    /// <summary>The note GİB expects on an invoice that also serves as the despatch advice.</summary>
    public const string ReplacesDespatchNote = "İrsaliye yerine geçer.";

    /// <summary>
    /// Returns the Invoice element. Throws <see cref="IntegratorRejectedException"/> when the seller lacks what GİB
    /// requires, so the person sending it learns what to fill in.
    /// </summary>
    public static XElement Write(InvoiceDocument document, SellerParty seller)
    {
        var sellerTaxNumber = RequireSeller(seller);
        var local = document.IssueDateUtc + TurkeyOffset;
        var currency = document.CurrencyCode;
        var foreign = !string.Equals(currency, LocalCurrency, StringComparison.OrdinalIgnoreCase);
        var lines = document.Lines.OrderBy(l => l.LineNumber).ToList();
        var buyer = document.Buyer;

        return new XElement(Invoice + "Invoice",
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            Basic("UBLVersionID", "2.1"),
            Basic("CustomizationID", "TR1.2"),
            Basic("ProfileID", Profile(document)),
            Basic("ID", document.DocumentNumber),
            Basic("CopyIndicator", "false"),
            Basic("UUID", document.Ettn.ToString()),
            Basic("IssueDate", Date(local)),
            Basic("IssueTime",
                (document.IssueTime ?? TimeOnly.FromDateTime(local)).ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            Basic("InvoiceTypeCode", InvoiceTypeCode(document.Kind)),
            string.IsNullOrWhiteSpace(document.Notes) ? null : Basic("Note", document.Notes.Trim()),
            document.ReplacesDespatch ? Basic("Note", ReplacesDespatchNote) : null,
            Basic("Note", AmountInWords.Note(document.PayableTotal, currency)),
            Basic("DocumentCurrencyCode", currency),
            Basic("LineCountNumeric", lines.Count.ToString(CultureInfo.InvariantCulture)),
            document.OrderReference is { } order
                ? new XElement(Cac + "OrderReference",
                    Basic("ID", order.Number),
                    Basic("IssueDate", Date(order.Date + TurkeyOffset)))
                : null,
            BillingReference(document),
            (document.DespatchReferences ?? []).Select(despatch =>
                new XElement(Cac + "DespatchDocumentReference",
                    Basic("ID", despatch.Number),
                    Basic("IssueDate", Date(despatch.Date + TurkeyOffset)))),
            Signature(sellerTaxNumber, seller),
            new XElement(Cac + "AccountingSupplierParty",
                Party(sellerTaxNumber, seller.Name, seller.TaxOffice, SellerCountry, seller.City!, seller.District!,
                    seller.AddressLine, seller.Email, seller.Phone, seller.Website,
                    Identification("MERSISNO", seller.MersisNo), Identification("TICARETSICILNO", seller.TradeRegisterNo))),
            new XElement(Cac + "AccountingCustomerParty",
                Party(buyer.TaxNumber, buyer.Name, buyer.TaxOffice, buyer.Country, buyer.City, buyer.District,
                    buyer.AddressLine, buyer.Email, buyer.Phone, null)),
            document.Export is { } export ? ForeignBuyer(export.ForeignBuyer) : null,
            PaymentMeans(document, currency),
            foreign
                ? new XElement(Cac + "PricingExchangeRate",
                    Basic("SourceCurrencyCode", currency),
                    Basic("TargetCurrencyCode", LocalCurrency),
                    Basic("CalculationRate", Number(document.ExchangeRate)))
                : null,
            VatTotal(document.VatTotal, lines, currency),
            WithholdingTotal(document.WithholdingTotal, lines, currency),
            new XElement(Cac + "LegalMonetaryTotal",
                Amount("LineExtensionAmount", document.SubTotal, currency),
                Amount("TaxExclusiveAmount", document.SubTotal - document.DiscountTotal, currency),
                Amount("TaxInclusiveAmount", document.Total, currency),
                Amount("AllowanceTotalAmount", document.DiscountTotal, currency),
                document.RoundingAmount != 0 ? Amount("PayableRoundingAmount", document.RoundingAmount, currency) : null,
                Amount("PayableAmount", document.PayableTotal, currency)),
            lines.Select(line => Line(line, currency, document.Export)));
    }

    /// <summary>GİB requires the seller's tax number and where it is; the rest is printed when present.</summary>
    internal static string RequireSeller(SellerParty seller)
    {
        var taxNumber = seller.TaxNumber?.Trim();
        var missing = new List<string>();
        if (taxNumber is null || taxNumber.Length is not (10 or 11) || !taxNumber.All(char.IsAsciiDigit))
        {
            missing.Add("vergi numarası (10 haneli VKN ya da 11 haneli TCKN)");
        }
        if (string.IsNullOrWhiteSpace(seller.City))
        {
            missing.Add("il");
        }
        if (string.IsNullOrWhiteSpace(seller.District))
        {
            missing.Add("ilçe");
        }

        return missing.Count == 0
            ? taxNumber!
            : throw new IntegratorRejectedException(
                $"E-belge göndermeden önce firmanın şu bilgileri doldurulmalı: {string.Join(", ", missing)}.");
    }

    private static string Profile(InvoiceDocument document) => document.DocumentKind == EDocumentKind.EArchive
        ? "EARSIVFATURA"
        : document.Scenario switch
        {
            DocumentScenario.Basic => "TEMELFATURA",
            DocumentScenario.Commercial => "TICARIFATURA",
            DocumentScenario.PassengerAccompanied => "YOLCUBERABERFATURA",
            DocumentScenario.Export => "IHRACAT",
            DocumentScenario.Public => "KAMU",
            _ => throw new IntegratorRejectedException($"{document.Scenario} senaryosu bir e-fatura senaryosu değil.")
        };

    private static string InvoiceTypeCode(DocumentInvoiceKind kind) => kind switch
    {
        DocumentInvoiceKind.Sale => "SATIS",
        DocumentInvoiceKind.Return => "IADE",
        DocumentInvoiceKind.Withholding => "TEVKIFAT",
        DocumentInvoiceKind.Exception => "ISTISNA",
        DocumentInvoiceKind.SpecialBase => "OZELMATRAH",
        DocumentInvoiceKind.ExportRegistered => "IHRACKAYITLI",
        _ => throw new IntegratorRejectedException($"{kind} fatura tipinin UBL-TR karşılığı yok.")
    };

    /// <summary>
    /// How and by when the buyer pays, when the invoice says so. A public-sector (KAMU) invoice always names the
    /// account the institution pays into, by bank transfer (code 42) unless another means is chosen; Finance does
    /// not issue one without it, and the check here keeps a stray document from going out without it. On other
    /// invoices an account alone says nothing about how to pay, so it is written only with a means or terms.
    /// </summary>
    private static XElement? PaymentMeans(InvoiceDocument document, string currency)
    {
        var publicSector = document is { DocumentKind: EDocumentKind.EInvoice, Scenario: DocumentScenario.Public };
        if (publicSector && document.PaymentIban is null)
        {
            throw new IntegratorRejectedException("Kamu faturasında alıcının ödeme yapacağı IBAN gerekli.");
        }

        var note = string.IsNullOrWhiteSpace(document.PaymentNote) ? null : document.PaymentNote.Trim();
        if (!publicSector && document.PaymentMeansCode is null && document.PaymentDueDate is null && note is null)
        {
            return null;
        }

        var iban = document.PaymentIban;
        return new XElement(Cac + "PaymentMeans",
            Basic("PaymentMeansCode", document.PaymentMeansCode ?? (iban is null ? "1" : "42")),
            document.PaymentDueDate is { } due ? Basic("PaymentDueDate", Date(due + TurkeyOffset)) : null,
            iban is null ? null : Basic("PaymentChannelCode", "BANKA"),
            note is null ? null : Basic("InstructionNote", note),
            iban is null
                ? null
                : new XElement(Cac + "PayeeFinancialAccount",
                    Basic("ID", iban),
                    Basic("CurrencyCode", currency)));
    }

    /// <summary>A return names the invoice it returns; GİB counts the reference only when its type code says IADE.</summary>
    private static XElement? BillingReference(InvoiceDocument document) =>
        document is { Kind: DocumentInvoiceKind.Return, ReturnInvoiceNumber: { } number }
            ? new XElement(Cac + "BillingReference",
                new XElement(Cac + "InvoiceDocumentReference",
                    Basic("ID", number),
                    document.ReturnInvoiceDate is { } date ? Basic("IssueDate", Date(date + TurkeyOffset)) : null,
                    Basic("DocumentTypeCode", "IADE")))
            : null;

    /// <summary>Says who signs; the integrator puts the signature itself in the extensions.</summary>
    internal static XElement Signature(string taxNumber, SellerParty seller) =>
        new(Cac + "Signature",
            new XElement(Cbc + "ID", new XAttribute("schemeID", "VKN_TCKN"), taxNumber),
            new XElement(Cac + "SignatoryParty",
                Identification(taxNumber.Length == 11 ? "TCKN" : "VKN", taxNumber),
                Address(null, seller.District!, seller.City!, SellerCountry)),
            new XElement(Cac + "DigitalSignatureAttachment",
                new XElement(Cac + "ExternalReference", Basic("URI", "#Signature"))));

    /// <summary>An 11-digit TCKN is a person, whose name GİB wants split; a VKN is a company with a name.</summary>
    internal static XElement Party(string taxNumber, string name, string? taxOffice, string country, string city,
        string district, string? addressLine, string? email, string? phone, string? website,
        params XElement?[] otherIdentifications)
    {
        var person = taxNumber.Length == 11;
        return new XElement(Cac + "Party",
            string.IsNullOrWhiteSpace(website) ? null : Basic("WebsiteURI", website.Trim()),
            Identification(person ? "TCKN" : "VKN", taxNumber),
            otherIdentifications,
            person ? null : new XElement(Cac + "PartyName", Basic("Name", name)),
            Address(addressLine, district, city, country),
            string.IsNullOrWhiteSpace(taxOffice)
                ? null
                : new XElement(Cac + "PartyTaxScheme", new XElement(Cac + "TaxScheme", Basic("Name", taxOffice.Trim()))),
            string.IsNullOrWhiteSpace(phone) && string.IsNullOrWhiteSpace(email)
                ? null
                : new XElement(Cac + "Contact",
                    string.IsNullOrWhiteSpace(phone) ? null : Basic("Telephone", phone.Trim()),
                    string.IsNullOrWhiteSpace(email) ? null : Basic("ElectronicMail", email.Trim())),
            person ? Person(name) : null);
    }

    internal static XElement? Identification(string scheme, string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : new XElement(Cac + "PartyIdentification", new XElement(Cbc + "ID", new XAttribute("schemeID", scheme), value.Trim()));

    internal static XElement Address(string? addressLine, string district, string city, string country) =>
        new(Cac + "PostalAddress",
            string.IsNullOrWhiteSpace(addressLine) ? null : Basic("StreetName", addressLine.Trim()),
            Basic("CitySubdivisionName", district),
            Basic("CityName", city),
            new XElement(Cac + "Country", Basic("Name", country)));

    /// <summary>The family name is taken as the last word, as the buyer copy keeps one name.</summary>
    private static XElement Person(string name)
    {
        var trimmed = name.Trim();
        var cut = trimmed.LastIndexOf(' ');
        return new XElement(Cac + "Person",
            Basic("FirstName", cut < 0 ? trimmed : trimmed[..cut].Trim()),
            Basic("FamilyName", cut < 0 ? trimmed : trimmed[(cut + 1)..]));
    }

    /// <summary>VAT is grouped by rate and exemption, as GİB prints one row per group.</summary>
    private static XElement VatTotal(decimal total, IReadOnlyList<InvoiceDocumentLine> lines, string currency) =>
        new(Cac + "TaxTotal",
            Amount("TaxAmount", total, currency),
            lines.GroupBy(l => (l.VatRate, Code: l.VatExemptionCode, Reason: l.VatExemptionReason))
                .OrderByDescending(g => g.Key.VatRate)
                .Select(g => TaxSubtotal(g.Sum(l => l.NetAmount), g.Sum(l => l.VatAmount), g.Key.VatRate,
                    VatCategory(g.Key.Code, g.Key.Reason), currency)));

    private static XElement? WithholdingTotal(decimal total, IReadOnlyList<InvoiceDocumentLine> lines, string currency)
    {
        var withheld = lines.Where(l => l.WithholdingCode is not null).ToList();
        return withheld.Count == 0
            ? null
            : new XElement(Cac + "WithholdingTaxTotal",
                Amount("TaxAmount", total, currency),
                withheld.GroupBy(l => (Code: l.WithholdingCode!, Rate: l.WithholdingRate ?? 0))
                    .Select(g => TaxSubtotal(g.Sum(l => l.VatAmount), g.Sum(l => l.WithholdingAmount), g.Key.Rate,
                        WithholdingCategory(g.Key.Code), currency)));
    }

    private static XElement TaxSubtotal(decimal taxable, decimal tax, decimal percent, XElement category, string currency) =>
        new(Cac + "TaxSubtotal",
            Amount("TaxableAmount", taxable, currency),
            Amount("TaxAmount", tax, currency),
            Basic("Percent", Number(percent)),
            category);

    private static XElement VatCategory(string? exemptionCode, string? exemptionReason) =>
        new(Cac + "TaxCategory",
            string.IsNullOrWhiteSpace(exemptionCode) ? null : Basic("TaxExemptionReasonCode", exemptionCode.Trim()),
            string.IsNullOrWhiteSpace(exemptionReason) ? null : Basic("TaxExemptionReason", exemptionReason.Trim()),
            new XElement(Cac + "TaxScheme", Basic("Name", "KDV"), Basic("TaxTypeCode", VatCode)));

    private static XElement WithholdingCategory(string code) =>
        new(Cac + "TaxCategory", new XElement(Cac + "TaxScheme", Basic("TaxTypeCode", code)));

    /// <summary>The customer abroad on an export; they need no Turkish tax number or district.</summary>
    private static XElement ForeignBuyer(InvoiceDocumentParty buyer) =>
        new(Cac + "BuyerCustomerParty",
            new XElement(Cac + "Party",
                Identification("PARTYTYPE", "EXPORT"),
                new XElement(Cac + "PartyName", Basic("Name", buyer.Name)),
                ForeignAddress("PostalAddress", buyer),
                new XElement(Cac + "PartyLegalEntity",
                    Basic("RegistrationName", buyer.Name),
                    string.IsNullOrWhiteSpace(buyer.TaxNumber) ? null : Basic("CompanyID", buyer.TaxNumber.Trim())),
                string.IsNullOrWhiteSpace(buyer.Email)
                    ? null
                    : new XElement(Cac + "Contact", Basic("ElectronicMail", buyer.Email.Trim()))));

    /// <summary>The schema wants a district; an address abroad often has none, so its city stands in.</summary>
    private static XElement ForeignAddress(string name, InvoiceDocumentParty buyer)
    {
        var address = Address(buyer.AddressLine,
            string.IsNullOrWhiteSpace(buyer.District) ? buyer.City : buyer.District, buyer.City, buyer.Country);
        address.Name = Cac + name;
        return address;
    }

    /// <summary>GİB reads an export's delivery from each line: where to, on what terms, the GTİP and how it travels.</summary>
    private static XElement Delivery(InvoiceDocumentLine line, InvoiceDocumentExport export) =>
        new(Cac + "Delivery",
            ForeignAddress("DeliveryAddress", export.ForeignBuyer),
            new XElement(Cac + "DeliveryTerms",
                new XElement(Cbc + "ID", new XAttribute("schemeID", "INCOTERMS"), export.IncotermsCode)),
            new XElement(Cac + "Shipment",
                Basic("ID", line.LineNumber.ToString(CultureInfo.InvariantCulture)),
                new XElement(Cac + "GoodsItem", Basic("RequiredCustomsID", line.CustomsCode ?? "")),
                new XElement(Cac + "ShipmentStage", Basic("TransportModeCode", export.TransportModeCode))));

    private static XElement Line(InvoiceDocumentLine line, string currency, InvoiceDocumentExport? export = null) =>
        new(Cac + "InvoiceLine",
            Basic("ID", line.LineNumber.ToString(CultureInfo.InvariantCulture)),
            string.IsNullOrWhiteSpace(line.Note) ? null : Basic("Note", line.Note.Trim()),
            new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", line.UnitCode), Number(line.Quantity)),
            Amount("LineExtensionAmount", line.NetAmount, currency),
            export is null ? null : Delivery(line, export),
            LineAllowance(line, currency),
            new XElement(Cac + "TaxTotal",
                Amount("TaxAmount", line.VatAmount, currency),
                TaxSubtotal(line.NetAmount, line.VatAmount, line.VatRate,
                    VatCategory(line.VatExemptionCode, line.VatExemptionReason), currency)),
            line.WithholdingCode is null
                ? null
                : new XElement(Cac + "WithholdingTaxTotal",
                    Amount("TaxAmount", line.WithholdingAmount, currency),
                    TaxSubtotal(line.VatAmount, line.WithholdingAmount, line.WithholdingRate ?? 0,
                        WithholdingCategory(line.WithholdingCode), currency)),
            new XElement(Cac + "Item",
                Basic("Name", line.Description),
                string.IsNullOrWhiteSpace(line.ProductCode)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", Basic("ID", line.ProductCode.Trim())),
                string.IsNullOrWhiteSpace(line.Barcode)
                    ? null
                    : new XElement(Cac + "StandardItemIdentification", Basic("ID", line.Barcode.Trim()))),
            new XElement(Cac + "Price",
                new XElement(Cbc + "PriceAmount", new XAttribute("currencyID", currency), Number(line.UnitPrice))));

    /// <summary>
    /// The line's discount, together with its share of the invoice-level discount: the share is already off the
    /// line's net amount and VAT base, so one allowance over the gross keeps the line adding up. A rate is given
    /// only when the line's own discount is all of it, as the two together are no exact rate of the gross.
    /// </summary>
    private static XElement? LineAllowance(InvoiceDocumentLine line, string currency)
    {
        var amount = line.DiscountAmount + line.InvoiceDiscountShare;
        return amount > 0
            ? new XElement(Cac + "AllowanceCharge",
                Basic("ChargeIndicator", "false"),
                line.InvoiceDiscountShare == 0 && line.GrossAmount > 0
                    ? Basic("MultiplierFactorNumeric", Number(line.DiscountRate / 100))
                    : null,
                Amount("Amount", amount, currency),
                Amount("BaseAmount", line.GrossAmount, currency))
            : null;
    }

    internal static XElement Basic(string name, string value) => new(Cbc + name, value);

    internal static XElement Amount(string name, decimal value, string currency) =>
        new(Cbc + name, new XAttribute("currencyID", currency), value.ToString("0.00", CultureInfo.InvariantCulture));

    internal static string Number(decimal value) => value.ToString("0.########", CultureInfo.InvariantCulture);

    internal static string Date(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
