using System.Globalization;
using EInvoice.Abstractions;
using Finance.Contracts;

namespace EInvoice.Integrators.MySoft;

/// <summary>Turns an issued document into MySoft's request. Amounts are sent as calculated, never recalculated.</summary>
internal static class MySoftMapper
{
    /// <summary>Turkey has no daylight saving since 2016; GİB dates are local.</summary>
    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    public static MySoftInvoiceRequest ToRequest(InvoiceDocument document, string? connectorGuid, string? sellerTaxNumber)
    {
        var local = document.IssueDateUtc + TurkeyOffset;
        var buyer = document.Buyer;
        var country = buyer.Country.ToUpper(CultureInfo.GetCultureInfo("tr-TR"));
        // A public-sector invoice is paid by the institution itself, into the account it names.
        var publicSector = document is { DocumentKind: EDocumentKind.EInvoice, Scenario: DocumentScenario.Public };
        if (publicSector && document.PaymentIban is null)
        {
            throw new IntegratorRejectedException("A public-sector (KAMU) invoice needs the IBAN the buyer pays into.");
        }

        return new MySoftInvoiceRequest
        {
            ConnectorGuid = connectorGuid,
            EDocumentType = document.DocumentKind == EDocumentKind.EInvoice ? "EFATURA" : "EARSIVFATURA",
            Profile = Profile(document.Scenario),
            InvoiceType = InvoiceType(document.Kind),
            Ettn = document.Ettn.ToString(),
            Prefix = document.DocumentNumber[..3],
            DocNo = document.DocumentNumber,
            DocDate = local.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            DocTime = local.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            CurrencyCode = document.CurrencyCode,
            CurrencyRate = document.ExchangeRate,
            BillingRefInvoiceNo = document.Kind == DocumentInvoiceKind.Return ? document.ReturnInvoiceNumber : null,
            BillingRefInvoiceDate = document is { Kind: DocumentInvoiceKind.Return, ReturnInvoiceDate: { } returnDate }
                ? (returnDate + TurkeyOffset).ToString("MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture)
                : null,
            Notes = string.IsNullOrWhiteSpace(document.Notes) ? [] : [new MySoftNote(document.Notes)],
            // E-archive goes to no inbox, so it carries no alias.
            PkAlias = document.DocumentKind == EDocumentKind.EInvoice ? buyer.PkAlias : null,
            ReferanceKey = document.DocumentNumber,
            TenantIdentifierNumber = string.IsNullOrWhiteSpace(sellerTaxNumber) ? null : sellerTaxNumber.Trim(),
            PublicServicePayeeVKN = publicSector ? buyer.TaxNumber : null,
            PublicServicePayeePartyName = publicSector ? buyer.Name : null,
            PublicServicePayeeCountry = publicSector ? country : null,
            PublicServicePayeeCity = publicSector ? buyer.City : null,
            PublicServicePayeeCitysubdivision = publicSector ? buyer.District : null,
            PaymentMeans = publicSector
                ? [new MySoftPaymentMeans("42", "BANKA", new MySoftFinancialAccount(document.CurrencyCode, document.PaymentIban!, ""))]
                : [],
            InvoiceAccount = new MySoftAccount
            {
                VknTckn = buyer.TaxNumber,
                AccountName = buyer.Name,
                TaxOfficeName = buyer.TaxOffice,
                CountryName = country,
                CityName = buyer.City,
                CitySubdivision = buyer.District,
                StreetName = buyer.AddressLine,
                Email1 = buyer.Email,
                Telephone1 = buyer.Phone,
                PersonInfo = buyer.TaxNumber.Length == 11 ? Person(buyer.Name) : null
            },
            InvoiceCalculation = new MySoftCalculation(
                LineExtensionAmount: document.SubTotal,
                TaxExclusiveAmount: document.SubTotal - document.DiscountTotal,
                TaxInclusiveAmount: document.Total,
                AllowanceTotalAmount: document.DiscountTotal,
                PayableAmount: document.PayableTotal),
            InvoiceDetail = document.Lines.Select(ToLine).ToList()
        };
    }

    private static MySoftLine ToLine(InvoiceDocumentLine line) => new()
    {
        ProductCode = line.ProductCode,
        ProductName = line.Description,
        UnitCode = line.UnitCode,
        Qty = line.Quantity,
        UnitPriceTra = line.UnitPrice,
        AmtTra = line.GrossAmount,
        VatRate = line.VatRate,
        AmtVatTra = line.VatAmount,
        TaxableAmtTra = line.NetAmount,
        TaxExemptionReasonCode = line.VatExemptionCode,
        TaxExemptionReasonName = line.VatExemptionReason,
        WithholdingTaxTypeCode = line.WithholdingCode,
        WithholdingTaxPercentage = line.WithholdingRate is { } rate ? (int)rate : null,
        WithholdingTaxableAmount = line.WithholdingCode is null ? null : line.VatAmount,
        WithholdingTaxAmount = line.WithholdingCode is null ? null : line.WithholdingAmount,
        AllowanceCharge = line.DiscountAmount > 0
            ? [new MySoftAllowance(false, line.DiscountRate / 100, 1, line.DiscountAmount, line.GrossAmount)]
            : []
    };

    /// <summary>A TCKN buyer is a person; GİB wants the family name apart, taken here as the last word.</summary>
    private static MySoftPerson Person(string name)
    {
        var cut = name.Trim().LastIndexOf(' ');
        return cut < 0 ? new MySoftPerson(name.Trim(), name.Trim()) : new MySoftPerson(name[..cut].Trim(), name[(cut + 1)..].Trim());
    }

    private static string Profile(DocumentScenario scenario) => scenario switch
    {
        DocumentScenario.Basic => "TEMELFATURA",
        DocumentScenario.Commercial => "TICARIFATURA",
        DocumentScenario.PassengerAccompanied => "YOLCUBERABERFATURA",
        DocumentScenario.Export => "IHRACAT",
        DocumentScenario.Public => "KAMU",
        DocumentScenario.EArchive => "EARSIVFATURA",
        _ => throw new IntegratorRejectedException($"MySoft does not support the scenario {scenario}.")
    };

    private static string InvoiceType(DocumentInvoiceKind kind) => kind switch
    {
        DocumentInvoiceKind.Sale => "SATIS",
        DocumentInvoiceKind.Return => "IADE",
        DocumentInvoiceKind.Withholding => "TEVKIFAT",
        DocumentInvoiceKind.Exception => "ISTISNA",
        DocumentInvoiceKind.SpecialBase => "OZELMATRAH",
        DocumentInvoiceKind.ExportRegistered => "IHRACKAYITLI",
        _ => throw new IntegratorRejectedException($"MySoft does not support the invoice kind {kind}.")
    };

    /// <summary>MySoft's status words, from its outbox API.</summary>
    public static DocumentStatus ToStatus(MySoftStatus status)
    {
        var text = status.InvoiceStatusText?.Trim().ToUpperInvariant();
        var state = text switch
        {
            "ALICIYA_ULASTI" or "KABUL_KUYRUGUNDA" or "RED_KUYRUGUNDA" or "YANIT_BEKLENIYOR" or "ONAYLANDI" => DocumentState.Delivered,
            "KABUL" => DocumentState.Accepted,
            "RED" => DocumentState.Rejected,
            "HATA" => DocumentState.Failed,
            "IPTAL_EDILDI" => DocumentState.Cancelled,
            _ => DocumentState.Processing
        };

        var detail = !string.IsNullOrWhiteSpace(status.DeclineReason) ? status.DeclineReason : status.EnvelopeStatusText;
        var providerStatus = status.GibEnvelopeStatusCode == 0
            ? status.InvoiceStatusText
            : $"{status.InvoiceStatusText} (GİB {status.GibEnvelopeStatusCode})";
        return new DocumentStatus(state, providerStatus, detail);
    }

    /// <summary>MySoft's status words, as they stand for an invoice this company received.</summary>
    public static InboxStatus ToInboxStatus(string? statusText, string? detail)
    {
        var text = statusText?.Trim().ToUpperInvariant();
        var state = text switch
        {
            "YANIT_BEKLENIYOR" => InboxState.AwaitingAnswer,
            "KABUL" or "KABUL_KUYRUGUNDA" => InboxState.Accepted,
            "RED" or "RED_KUYRUGUNDA" => InboxState.Rejected,
            "IPTAL_EDILDI" => InboxState.Cancelled,
            _ => InboxState.Received
        };

        return new InboxStatus(state, statusText, string.IsNullOrWhiteSpace(detail) ? null : detail.Trim());
    }

    public static InboxItem ToInboxItem(MySoftInboxItem item)
    {
        if (!Guid.TryParse(item.Ettn, out var ettn))
        {
            throw new IntegratorUnavailableException($"MySoft listed an invoice without a valid ETTN ({item.Ettn ?? "none"}).");
        }

        var issued = DateTime.TryParse(item.DocDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var docDate)
            ? DateOnly.FromDateTime(docDate)
            : DateOnly.MinValue;
        return new InboxItem(ettn, item.DocNo ?? "", item.Profile ?? "TEMELFATURA", item.InvoiceType, issued,
            ToUtc(item.CreateDate) ?? DateTime.SpecifyKind(docDate - TurkeyOffset, DateTimeKind.Utc),
            item.VknTckn ?? "", item.AccountName ?? "", item.CurrencyCode ?? "TRY",
            item.CurrencyRate > 0 ? item.CurrencyRate : null,
            item.TaxExclusiveAmount, item.TaxTotalTra, item.PayableAmount, ToInboxStatus(item.InvoiceStatusText, null));
    }

    /// <summary>The query's days, in Turkey's calendar.</summary>
    public static string TurkeyDate(DateTime utc) =>
        (DateTime.SpecifyKind(utc, DateTimeKind.Utc) + TurkeyOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>MySoft's times carry no zone unless they say so; without one they are Turkey's.</summary>
    private static DateTime? ToUtc(string? value)
    {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return null;
        }

        var time = value!.IndexOfAny(['T', ' ']);
        var hasZone = value.EndsWith('Z') || (time >= 0 && value.LastIndexOfAny(['+', '-']) > time);
        return hasZone ? parsed.UtcDateTime : DateTime.SpecifyKind(parsed.DateTime - TurkeyOffset, DateTimeKind.Utc);
    }
}
