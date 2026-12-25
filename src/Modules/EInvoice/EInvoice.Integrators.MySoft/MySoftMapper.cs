using System.Globalization;
using EInvoice.Abstractions;
using Finance.Contracts;
using EInvoice.Abstractions.Enums;
using Finance.Contracts.Enums;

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
            throw new IntegratorRejectedException("Kamu faturasında alıcının ödeme yapacağı IBAN gerekli.");
        }

        // MySoft takes export fields in its own shape, which has not been worked out: better refuse than send half.
        if (document.Export is not null)
        {
            throw new IntegratorRejectedException("MySoft ile ihracat faturası gönderimi henüz desteklenmiyor.");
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
            DocTime = (document.IssueTime ?? TimeOnly.FromDateTime(local)).ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            CurrencyCode = document.CurrencyCode,
            CurrencyRate = document.ExchangeRate,
            BillingRefInvoiceNo = document.Kind == DocumentInvoiceKind.Return ? document.ReturnInvoiceNumber : null,
            BillingRefInvoiceDate = document is { Kind: DocumentInvoiceKind.Return, ReturnInvoiceDate: { } returnDate }
                ? (returnDate + TurkeyOffset).ToString("MM/dd/yyyy HH:mm:ss", CultureInfo.InvariantCulture)
                : null,
            OrderNo = document.OrderReference?.Number,
            OrderDate = document.OrderReference is { } order ? UsDate(order.Date) : null,
            WaybillInfo = (document.DespatchReferences ?? [])
                // Unlike the other dates, and unlike its documentation, the service takes this one as yyyy-MM-dd.
                .Select(r => new MySoftWaybillInfo(r.Number, (r.Date + TurkeyOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
                .ToList(),
            Notes = InvoiceNotes(document),
            // E-archive goes to no inbox, so it carries no alias.
            PkAlias = document.DocumentKind == EDocumentKind.EInvoice ? buyer.PkAlias : null,
            ReferanceKey = document.DocumentNumber,
            TenantIdentifierNumber = string.IsNullOrWhiteSpace(sellerTaxNumber) ? null : sellerTaxNumber.Trim(),
            PublicServicePayeeVKN = publicSector ? buyer.TaxNumber : null,
            PublicServicePayeePartyName = publicSector ? buyer.Name : null,
            PublicServicePayeeCountry = publicSector ? country : null,
            PublicServicePayeeCity = publicSector ? buyer.City : null,
            PublicServicePayeeCitysubdivision = publicSector ? buyer.District : null,
            PaymentMeans = PaymentMeans(document, publicSector),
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
                PayableAmount: document.PayableTotal,
                PayableRoundingAmount: document.RoundingAmount),
            InvoiceDetail = document.Lines.Select(ToLine).ToList()
        };
    }

    // MySoftLine has ProductCode only (no dedicated Barcode / StandardItemIdentification field in MySoft's API model).
    private static MySoftLine ToLine(InvoiceDocumentLine line) => new()
    {
        ProductCode = line.ProductCode,
        ProductName = line.Description,
        Note = string.IsNullOrWhiteSpace(line.Note) ? null : line.Note.Trim(),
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
        // The share of the invoice-level discount is already off the line's taxable amount, so it is sent with the
        // line's own discount as one allowance over the gross.
        AllowanceCharge = line.DiscountAmount + line.InvoiceDiscountShare > 0
            ? [new MySoftAllowance(false,
                line.InvoiceDiscountShare == 0
                    ? line.DiscountRate / 100
                    : Math.Round((line.DiscountAmount + line.InvoiceDiscountShare) / line.GrossAmount, 6),
                1, line.DiscountAmount + line.InvoiceDiscountShare, line.GrossAmount)]
            : []
    };

    private static string UsDate(DateTime utc) => (utc + TurkeyOffset).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    private static List<MySoftNote> InvoiceNotes(InvoiceDocument document)
    {
        var notes = new List<MySoftNote>();
        if (!string.IsNullOrWhiteSpace(document.Notes))
        {
            notes.Add(new MySoftNote(document.Notes));
        }
        if (document.ReplacesDespatch)
        {
            notes.Add(new MySoftNote("İrsaliye yerine geçer."));
        }

        return notes;
    }

    /// <summary>
    /// A public-sector invoice names the account the institution pays into; other invoices carry a means only when
    /// one is chosen. MySoft's request has no due date or instruction field, so the note goes with the account.
    /// </summary>
    private static List<MySoftPaymentMeans> PaymentMeans(InvoiceDocument document, bool publicSector)
    {
        if (!publicSector && document.PaymentMeansCode is null)
        {
            return [];
        }

        var account = document.PaymentIban is { } iban
            ? new MySoftFinancialAccount(document.CurrencyCode, iban, document.PaymentNote?.Trim() ?? "")
            : null;
        return
        [
            new MySoftPaymentMeans(document.PaymentMeansCode ?? (account is null ? "1" : "42"),
                account is null ? null : "BANKA", account)
        ];
    }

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
        _ => throw new IntegratorRejectedException($"MySoft {scenario} senaryosunu desteklemiyor.")
    };

    private static string InvoiceType(DocumentInvoiceKind kind) => kind switch
    {
        DocumentInvoiceKind.Sale => "SATIS",
        DocumentInvoiceKind.Return => "IADE",
        DocumentInvoiceKind.Withholding => "TEVKIFAT",
        DocumentInvoiceKind.Exception => "ISTISNA",
        DocumentInvoiceKind.SpecialBase => "OZELMATRAH",
        DocumentInvoiceKind.ExportRegistered => "IHRACKAYITLI",
        _ => throw new IntegratorRejectedException($"MySoft {kind} fatura tipini desteklemiyor.")
    };

    public static MySoftDespatchRequest ToDespatchRequest(DespatchDocument document, string? connectorGuid, string? sellerTaxNumber)
    {
        var issued = document.IssueDateUtc + TurkeyOffset;
        var shipped = document.ShipmentDateUtc + TurkeyOffset;
        var receiver = document.Receiver;
        var delivery = document.DeliveryAddress;
        var transport = document.Transport;
        var turkey = new MySoftCountry("TR", "TÜRKİYE");

        return new MySoftDespatchRequest
        {
            Prefix = document.DocumentNumber[..3],
            Ettn = document.Ettn.ToString(),
            ConnectorGuid = connectorGuid,
            DocNo = document.DocumentNumber,
            DocDate = issued.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            DocTime = issued.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            ActualReferalDate = shipped.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            ActualReferalTime = shipped.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            PkAlias = receiver.PkAlias,
            ReferanceKey = document.DocumentNumber,
            TenantIdentifierNumber = string.IsNullOrWhiteSpace(sellerTaxNumber) ? null : sellerTaxNumber.Trim(),
            DeliveryAccount = new MySoftDespatchAccount(receiver.Name, receiver.TaxNumber, new MySoftName(receiver.City),
                turkey, receiver.District, new MySoftName(receiver.TaxOffice), receiver.Email, receiver.AddressLine),
            CargoAccount = transport.CarrierTaxNumber is { } carrier
                ? new MySoftDespatchParty(transport.CarrierName ?? "", carrier, new MySoftName(transport.CarrierCity), turkey,
                    transport.CarrierDistrict ?? "")
                : null,
            DeliveryAddress = new MySoftDespatchAddress(new MySoftName(delivery.City), turkey, delivery.District, delivery.AddressLine,
                document.DeliveryPostalCode),
            DriverIdentifierNumber = transport.DriverIdNumber,
            DriverName = transport.DriverName,
            DriverSurname = transport.DriverSurname,
            LisancePlate = transport.VehiclePlate,
            TrailerNo = transport.TrailerPlate,
            Notes = string.IsNullOrWhiteSpace(document.Notes) ? [] : [new MySoftNote(document.Notes)],
            // MySoftDespatchProduct has ProductCode and ProductName only (no Barcode field in MySoft's API model).
            DespatchDetail = document.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new MySoftDespatchLine(new MySoftDespatchProduct(l.ProductCode, l.Description), l.UnitCode, l.Quantity,
                    l.UnitPrice, l.Amount, "TRY"))
                .ToList()
        };
    }

    /// <summary>MySoft's despatch status words; a receipt advice from the receiver reads as accepted.</summary>
    public static DocumentStatus ToDespatchStatus(MySoftDespatchStatus status)
    {
        var text = status.DespatchStatusText?.Trim().ToUpperInvariant();
        var state = text switch
        {
            "GIBE_GONDERILDI" or "ALICIYA_ULASTI" or "YANIT_BEKLENIYOR" => DocumentState.Delivered,
            "YANITLANDI" or "ISLENDI" => DocumentState.Accepted,
            "HATA" => DocumentState.Failed,
            "IPTAL_EDILDI" => DocumentState.Cancelled,
            _ => DocumentState.Processing
        };

        var providerStatus = status.EnvelopeStatusCode == 0
            ? status.DespatchStatusText
            : $"{status.DespatchStatusText} (GİB {status.EnvelopeStatusCode})";
        return new DocumentStatus(state, providerStatus, status.EnvelopeStatusText);
    }

    /// <summary>MySoft's status words, from its outbox API.</summary>
    public static DocumentStatus ToStatus(MySoftStatus status, EDocumentKind kind = EDocumentKind.EInvoice)
    {
        var text = status.InvoiceStatusText?.Trim().ToUpperInvariant();
        var state = text switch
        {
            // Nobody answers an e-archive invoice, so GİB's approval is the end of it.
            "ONAYLANDI" when kind == EDocumentKind.EArchive => DocumentState.Accepted,
            "ALICIYA_ULASTI" or "KABUL_KUYRUGUNDA" or "RED_KUYRUGUNDA" or "YANIT_BEKLENIYOR" or "ONAYLANDI" => DocumentState.Delivered,
            "KABUL" => DocumentState.Accepted,
            "RED" => DocumentState.Rejected,
            "HATA" => DocumentState.Failed,
            "IPTAL_EDILDI" => DocumentState.Cancelled,
            _ => DocumentState.Processing
        };

        var detail = !string.IsNullOrWhiteSpace(status.DeclineReason) ? status.DeclineReason : status.EnvelopeStatusText;
        var providerStatus = status.EnvelopeStatusCode is null or 0
            ? status.InvoiceStatusText
            : $"{status.InvoiceStatusText} (GİB {status.EnvelopeStatusCode})";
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
            throw new IntegratorUnavailableException($"MySoft geçerli ETTN'si olmayan bir fatura listeledi ({item.Ettn ?? "yok"}).");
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

    public static DespatchInboxItem ToDespatchInboxItem(MySoftDespatchInboxItem item)
    {
        if (!Guid.TryParse(item.Ettn, out var ettn))
        {
            throw new IntegratorUnavailableException($"MySoft geçerli ETTN'si olmayan bir irsaliye listeledi ({item.Ettn ?? "yok"}).");
        }

        var issued = DateTime.TryParse(item.DocDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var docDate)
            ? DateOnly.FromDateTime(docDate)
            : DateOnly.MinValue;
        var state = item.DespatchStatusText?.Trim().ToUpperInvariant() switch
        {
            "YANITLANDI" or "ISLENDI" => DespatchInboxState.Answered,
            "IPTAL_EDILDI" => DespatchInboxState.Cancelled,
            _ => DespatchInboxState.AwaitingReceipt
        };
        return new DespatchInboxItem(ettn, item.DocNo ?? "", issued,
            ToUtc(item.CreateDate) ?? DateTime.SpecifyKind(docDate - TurkeyOffset, DateTimeKind.Utc),
            item.VknTckn ?? "", item.AccountName ?? "", state, item.DespatchStatusText);
    }

    public static MySoftReceiptRequest ToReceiptRequest(ReceiptAdvice advice)
    {
        var issued = advice.IssuedAtUtc + TurkeyOffset;
        var delivered = advice.DeliveredAtUtc + TurkeyOffset;
        return new MySoftReceiptRequest(advice.DespatchEttn.ToString(), advice.LocalId.ToString(),
            issued.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), issued.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            delivered.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), delivered.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
            advice.Note, "SEVK", advice.LocalId.ToString(),
            string.IsNullOrWhiteSpace(advice.CompanyTaxNumber) ? null : advice.CompanyTaxNumber.Trim(),
            advice.Lines.Select((l, i) => new MySoftReceiptLine(
                int.TryParse(l.LineId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : i + 1,
                l.ReceivedQuantity, l.OversupplyQuantity, l.RejectedQuantity, l.ShortQuantity, l.RejectReason, l.ItemName, l.UnitCode)).ToList());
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
