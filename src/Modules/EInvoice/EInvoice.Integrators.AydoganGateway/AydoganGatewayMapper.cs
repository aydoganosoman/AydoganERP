using System.Globalization;
using EInvoice.Abstractions;
using EInvoice.Abstractions.Enums;
using EInvoice.Integrators.AydoganGateway.Enums;
using Finance.Contracts;
using Finance.Contracts.Enums;

namespace EInvoice.Integrators.AydoganGateway;

internal static class AydoganGatewayMapper
{
    /// <summary>Turkey keeps UTC+3 all year.</summary>
    internal static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);

    private const string ReplacesDespatchNote = "İrsaliye yerine geçer.";
    private const string ForeignBuyerFallbackVkn = "2222222222";
    private const string VatCode = "0015";

    public static GatewayInvoicePayload ToInvoicePayload(InvoiceDocument document, SellerParty seller)
    {
        var sellerTaxNumber = RequireSeller(seller);
        var local = document.IssueDateUtc + TurkeyOffset;
        var isEInvoice = document.DocumentKind == EDocumentKind.EInvoice;
        var publicSector = isEInvoice && document.Scenario == DocumentScenario.Public;
        if (publicSector && string.IsNullOrWhiteSpace(document.PaymentIban))
        {
            throw new IntegratorRejectedException("Kamu faturasında alıcının ödeme yapacağı IBAN gerekli.");
        }

        GatewayPartyInfo buyer;
        GatewayDeliveryInfo? delivery = null;
        if (document.Export is { } export)
        {
            var foreignBuyer = export.ForeignBuyer;
            var foreignTaxNumber = IsTenOrElevenDigits(foreignBuyer.TaxNumber)
                ? foreignBuyer.TaxNumber.Trim()
                : ForeignBuyerFallbackVkn;
            buyer = ToParty(foreignBuyer, foreignTaxNumber, isEInvoice ? document.Buyer.PkAlias : null);
            delivery = new GatewayDeliveryInfo
            {
                DeliveryTermCode = export.IncotermsCode,
                TransportModeCode = export.TransportModeCode,
                DeliveryAddress = ToAddress(foreignBuyer)
            };
        }
        else
        {
            buyer = ToParty(document.Buyer, document.Buyer.TaxNumber.Trim(), isEInvoice ? document.Buyer.PkAlias : null);
        }

        var lines = document.Lines.OrderBy(l => l.LineNumber).Select(ToInvoiceLine).ToList();

        return new GatewayInvoicePayload
        {
            ExternalRef = document.DocumentNumber,
            DocumentType = isEInvoice ? "EFATURA" : "EARSIVFATURA",
            ProfileCode = Profile(document.Scenario),
            InvoiceTypeCode = InvoiceType(document.Kind),
            DocumentNumber = document.DocumentNumber,
            SeriesPrefix = document.DocumentNumber.Length >= 3 ? document.DocumentNumber[..3] : null,
            Uuid = document.Ettn.ToString(),
            BillingReference =
                document is { Kind: DocumentInvoiceKind.Return, ReturnInvoiceNumber: { Length: > 0 } returnNumber }
                    ? new GatewayDocumentReferenceInfo
                    {
                        Id = returnNumber,
                        IssueDate = document.ReturnInvoiceDate is { } returnDate
                            ? DateTime.SpecifyKind(returnDate + TurkeyOffset, DateTimeKind.Unspecified)
                            : null
                    }
                    : null,
            // Gateway invoice mappers treat IssueDate + IssueTime as Turkey local time.
            IssueDate = DateTime.SpecifyKind(local.Date, DateTimeKind.Unspecified),
            IssueTime = (document.IssueTime ?? TimeOnly.FromDateTime(local)).ToTimeSpan(),
            DocumentCurrencyCode = document.CurrencyCode,
            TaxCurrencyCode = "TRY",
            ExchangeRate = document.ExchangeRate,
            Seller = ToSellerParty(seller, sellerTaxNumber),
            Buyer = buyer,
            Payee = publicSector ? buyer : null,
            OrderReference = document.OrderReference is { } order
                ? new GatewayDocumentReferenceInfo
                {
                    Id = order.Number,
                    IssueDate = DateTime.SpecifyKind((order.Date + TurkeyOffset).Date, DateTimeKind.Unspecified)
                }
                : null,
            DespatchDocumentReferences = (document.DespatchReferences ?? [])
                .Select(r => new GatewayDocumentReferenceInfo
                {
                    Id = r.Number,
                    IssueDate = DateTime.SpecifyKind((r.Date + TurkeyOffset).Date, DateTimeKind.Unspecified)
                })
                .ToList(),
            Delivery = delivery,
            PaymentMeans = ToPaymentMeans(document),
            Notes = ToInvoiceNotes(document),
            Lines = lines,
            Totals = new GatewayInvoiceTotalsPayload
            {
                LineExtensionAmount = document.SubTotal,
                TaxExclusiveAmount = document.SubTotal - document.DiscountTotal,
                TaxInclusiveAmount = document.Total,
                AllowanceTotalAmount = document.DiscountTotal,
                ChargeTotalAmount = 0,
                PrepaidAmount = 0,
                PayableRoundingAmount = document.RoundingAmount,
                PayableAmount = document.PayableTotal,
                TaxTotals = document.Lines
                    .GroupBy(l => l.VatRate)
                    .OrderBy(g => g.Key)
                    .Select(g => new GatewayTaxInfo
                    {
                        TaxCategoryCode = "KDV",
                        TaxTypeCode = VatCode,
                        TaxName = "KDV",
                        TaxRate = g.Key,
                        TaxableAmount = g.Sum(l => l.NetAmount),
                        TaxAmount = g.Sum(l => l.VatAmount)
                    })
                    .ToList()
            }
        };
    }

    public static GatewayDispatchPayload ToDispatchPayload(DespatchDocument document, SellerParty seller)
    {
        var sellerTaxNumber = RequireSeller(seller);
        var transport = document.Transport;

        return new GatewayDispatchPayload
        {
            ExternalRef = document.DocumentNumber,
            DocumentNumber = document.DocumentNumber,
            SeriesPrefix = document.DocumentNumber.Length >= 3 ? document.DocumentNumber[..3] : null,
            Uuid = document.Ettn.ToString(),
            ProfileCode = "TEMELIRSALIYE",
            DespatchTypeCode = "SEVK",
            // Gateway despatch mappers expect UTC timestamps and add +3h themselves.
            DocumentDate = DateTime.SpecifyKind(document.IssueDateUtc, DateTimeKind.Utc),
            ActualDespatchDate = DateTime.SpecifyKind(document.ShipmentDateUtc, DateTimeKind.Utc),
            Seller = ToSellerParty(seller, sellerTaxNumber),
            Buyer = ToParty(document.Receiver, document.Receiver.TaxNumber.Trim(), document.Receiver.PkAlias),
            DeliveryAddress = ToAddress(document.DeliveryAddress, document.DeliveryPostalCode),
            Transport = new GatewayDispatchTransportInfo
            {
                CarrierTaxNumber = transport.CarrierTaxNumber,
                CarrierName = transport.CarrierName,
                CarrierCity = transport.CarrierCity,
                CarrierDistrict = transport.CarrierDistrict,
                DriverName = transport.DriverName,
                DriverSurname = transport.DriverSurname,
                DriverIdNumber = transport.DriverIdNumber,
                VehiclePlate = transport.VehiclePlate,
                TrailerPlate = transport.TrailerPlate
            },
            Notes = string.IsNullOrWhiteSpace(document.Notes) ? [] : [document.Notes.Trim()],
            Lines = document.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new GatewayDispatchLinePayload
                {
                    LineId = l.LineNumber.ToString(CultureInfo.InvariantCulture),
                    ItemCode = l.ProductCode,
                    Barcode = l.Barcode,
                    ItemName = l.Description,
                    Quantity = l.Quantity,
                    UnitCode = l.UnitCode,
                    UnitPrice = l.UnitPrice,
                    LineTotalAmount = l.Amount,
                    CurrencyCode = "TRY"
                })
                .ToList()
        };
    }

    public static GatewayReceiptAdviceRequest ToReceiptAdviceRequest(ReceiptAdvice advice) =>
        new(
            LocalId: advice.LocalId.ToString(),
            DespatchEttn: advice.DespatchEttn.ToString(),
            DeliveredAtUtc: DateTime.SpecifyKind(advice.DeliveredAtUtc, DateTimeKind.Utc),
            IssuedAtUtc: DateTime.SpecifyKind(advice.IssuedAtUtc, DateTimeKind.Utc),
            Note: advice.Note,
            CompanyTaxNumber: advice.CompanyTaxNumber,
            Lines: advice.Lines
                .Select(l => new GatewayReceiptAdviceLineRequest(
                    l.LineId,
                    l.ReceivedQuantity,
                    l.RejectedQuantity,
                    l.ShortQuantity,
                    l.OversupplyQuantity,
                    l.RejectReason,
                    l.ItemName,
                    l.UnitCode))
                .ToList());

    public static DocumentStatus ToDocumentStatus(GatewayInvoiceStatusInfo info)
    {
        var state = info.Status switch
        {
            GatewayEInvoiceStatus.Accepted => DocumentState.Accepted,
            GatewayEInvoiceStatus.Rejected or GatewayEInvoiceStatus.Returned => DocumentState.Rejected,
            GatewayEInvoiceStatus.Error => DocumentState.Failed,
            GatewayEInvoiceStatus.Cancelled or GatewayEInvoiceStatus.EArchiveCancelled => DocumentState.Cancelled,
            GatewayEInvoiceStatus.SentToGib
            or GatewayEInvoiceStatus.Delivered
            or GatewayEInvoiceStatus.WaitingForAcceptance
            or GatewayEInvoiceStatus.PendingAnswer => DocumentState.Delivered,
            _ => DocumentState.Processing
        };

        var statusText = string.IsNullOrWhiteSpace(info.StatusText) ? info.Status.ToString() : info.StatusText.Trim();
        var providerStatus = info.EnvelopeStatusCode is { Length: > 0 } code && code != "0"
            ? $"{statusText} ({code})"
            : statusText;

        var detail = !string.IsNullOrWhiteSpace(info.DeclineReason)
            ? info.DeclineReason.Trim()
            : string.IsNullOrWhiteSpace(info.EnvelopeStatusText)
                ? null
                : info.EnvelopeStatusText.Trim();

        return new DocumentStatus(state, providerStatus, detail);
    }

    public static InboxStatus ToInboxStatus(
        GatewayEInvoiceStatus status,
        string? statusText,
        string? detail,
        string? profileCode = null)
    {
        var state = status switch
        {
            GatewayEInvoiceStatus.Accepted => InboxState.Accepted,
            GatewayEInvoiceStatus.Rejected or GatewayEInvoiceStatus.Returned => InboxState.Rejected,
            GatewayEInvoiceStatus.Cancelled or GatewayEInvoiceStatus.EArchiveCancelled => InboxState.Cancelled,
            GatewayEInvoiceStatus.WaitingForAcceptance or GatewayEInvoiceStatus.PendingAnswer => InboxState.AwaitingAnswer,
            GatewayEInvoiceStatus.Delivered or GatewayEInvoiceStatus.SentToGib
                when string.Equals(profileCode, "TICARIFATURA", StringComparison.OrdinalIgnoreCase) => InboxState.AwaitingAnswer,
            _ => InboxState.Received
        };

        return new InboxStatus(
            state,
            string.IsNullOrWhiteSpace(statusText) ? status.ToString() : statusText.Trim(),
            string.IsNullOrWhiteSpace(detail) ? null : detail.Trim());
    }

    public static DespatchInboxState ToDespatchInboxState(GatewayEInvoiceStatus status) => status switch
    {
        GatewayEInvoiceStatus.Accepted => DespatchInboxState.Answered,
        GatewayEInvoiceStatus.Cancelled or GatewayEInvoiceStatus.EArchiveCancelled => DespatchInboxState.Cancelled,
        _ => DespatchInboxState.AwaitingReceipt
    };

    public static TaxpayerInfo? ToTaxpayerInfo(GatewayGibAccountInfo info, DateTime nowUtc)
    {
        if (!info.IsEInvoiceUser || string.IsNullOrWhiteSpace(info.IdentifierNumber))
        {
            return null;
        }

        var activeAliases = (info.Aliases ?? [])
            .Where(a =>
                !string.IsNullOrWhiteSpace(a.Alias)
                && (a.DeletedAt is null || a.DeletedAt.Value.Year <= 1 || a.DeletedAt.Value > nowUtc))
            .ToList();

        // MySoft sets DocumentType (1=invoice, 2=despatch) and AliasType (1=PK, 2=GB).
        // Bien leaves DocumentType=0 and returns PK aliases only.
        if (activeAliases.Any(a => a.DocumentType > 0))
        {
            var invoiceAliases = activeAliases
                .Where(a => a.AliasType == 1 && a.DocumentType == 1)
                .Select(a => a.Alias!.Trim())
                .Distinct()
                .ToList();
            var despatchAliases = activeAliases
                .Where(a => a.AliasType == 1 && a.DocumentType == 2)
                .Select(a => a.Alias!.Trim())
                .Distinct()
                .ToList();
            return new TaxpayerInfo(info.IdentifierNumber.Trim(), info.Title ?? string.Empty, invoiceAliases, despatchAliases);
        }

        var aliases = activeAliases
            .Select(a => a.Alias!.Trim())
            .Distinct()
            .ToList();
        return new TaxpayerInfo(info.IdentifierNumber.Trim(), info.Title ?? string.Empty, aliases, DespatchAliases: null);
    }

    public static InboxItem? ToInboxItem(GatewayIncomingInvoiceSummary item, DateTime nowUtc)
    {
        if (!Guid.TryParse(item.Ettn ?? item.DocumentId, out var ettn))
        {
            return null;
        }

        var issueDate = item.IssueDate is { } d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(nowUtc);
        var receivedAt = item.IssueDate is { } r ? DateTime.SpecifyKind(r, DateTimeKind.Utc) : nowUtc;
        var profile = string.IsNullOrWhiteSpace(item.ProfileCode) ? "TEMELFATURA" : item.ProfileCode.Trim();

        return new InboxItem(
            Ettn: ettn,
            DocumentNumber: item.DocumentNo ?? string.Empty,
            Profile: profile,
            InvoiceTypeCode: item.InvoiceTypeCode,
            IssueDate: issueDate,
            ReceivedAt: receivedAt,
            SenderTaxNumber: item.SenderTaxNumber ?? string.Empty,
            SenderName: item.SenderName ?? string.Empty,
            Currency: string.IsNullOrWhiteSpace(item.CurrencyCode) ? "TRY" : item.CurrencyCode.Trim(),
            ExchangeRate: item.CurrencyRate,
            TaxExclusiveAmount: item.TaxExclusiveAmount ?? 0m,
            TaxTotal: item.TaxTotalAmount ?? 0m,
            PayableAmount: item.PayableAmount ?? 0m,
            Status: ToInboxStatus(item.Status, item.StatusText, null, profile));
    }

    public static DespatchInboxItem? ToDespatchInboxItem(GatewayIncomingDespatchSummary item, DateTime nowUtc)
    {
        if (!Guid.TryParse(item.Ettn ?? item.DocumentId, out var ettn))
        {
            return null;
        }

        var issueDate = item.IssueDate is { } d ? DateOnly.FromDateTime(d) : DateOnly.FromDateTime(nowUtc);
        var receivedAt = item.IssueDate is { } r ? DateTime.SpecifyKind(r, DateTimeKind.Utc) : nowUtc;

        return new DespatchInboxItem(
            Ettn: ettn,
            DocumentNumber: item.DocumentNo ?? string.Empty,
            IssueDate: issueDate,
            ReceivedAt: receivedAt,
            SenderTaxNumber: item.SenderTaxNumber ?? string.Empty,
            SenderName: item.SenderName ?? string.Empty,
            State: ToDespatchInboxState(item.Status),
            ProviderStatus: string.IsNullOrWhiteSpace(item.StatusText) ? item.Status.ToString() : item.StatusText.Trim());
    }

    public static DespatchAnswer ToDespatchAnswer(GatewayDespatchAnswerInfo info) =>
        new(
            Number: info.DocumentNo,
            Ettn: info.Ettn,
            IssuedAt: DateTime.SpecifyKind(info.IssuedAtUtc, DateTimeKind.Utc),
            DeliveredAt: info.DeliveredAtUtc is { } delivered ? DateTime.SpecifyKind(delivered, DateTimeKind.Utc) : null,
            Note: info.Note,
            Lines: (info.Lines ?? [])
                .Select(l => new DespatchAnswerLine(
                    LineId: l.LineId ?? string.Empty,
                    ItemName: l.ItemName ?? string.Empty,
                    UnitCode: string.IsNullOrWhiteSpace(l.UnitCode) ? "C62" : l.UnitCode,
                    ReceivedQuantity: l.ReceivedQuantity,
                    RejectedQuantity: l.RejectedQuantity,
                    ShortQuantity: l.ShortQuantity,
                    OversupplyQuantity: l.OversupplyQuantity,
                    RejectReason: l.RejectReason))
                .ToList());

    private static GatewayInvoiceLinePayload ToInvoiceLine(InvoiceDocumentLine line)
    {
        var totalDiscount = line.DiscountAmount + line.InvoiceDiscountShare;
        var taxes = new List<GatewayTaxInfo>
        {
            new()
            {
                TaxCategoryCode = "KDV",
                TaxTypeCode = VatCode,
                TaxName = "KDV",
                TaxRate = line.VatRate,
                TaxableAmount = line.NetAmount,
                TaxAmount = line.VatAmount,
                ExemptionReasonCode = line.VatExemptionCode,
                ExemptionReasonText = line.VatExemptionReason
            }
        };

        if (!string.IsNullOrWhiteSpace(line.WithholdingCode))
        {
            taxes.Add(new GatewayTaxInfo
            {
                TaxCategoryCode = "TEVKIFAT",
                TaxTypeCode = line.WithholdingCode,
                WithholdingCode = line.WithholdingCode,
                TaxRate = line.WithholdingRate ?? 0,
                TaxableAmount = line.VatAmount,
                TaxAmount = line.WithholdingAmount
            });
        }

        return new GatewayInvoiceLinePayload
        {
            LineId = line.LineNumber.ToString(CultureInfo.InvariantCulture),
            SellersItemIdentification = line.ProductCode,
            StandardItemIdentification = line.Barcode,
            ItemName = line.Description,
            Classifications = string.IsNullOrWhiteSpace(line.CustomsCode)
                ? []
                : [new GatewayItemClassification("GTIP", line.CustomsCode.Trim())],
            Quantity = line.Quantity,
            UnitCode = line.UnitCode,
            UnitPrice = line.UnitPrice,
            AllowanceTotalAmount = totalDiscount,
            ChargeTotalAmount = 0,
            AllowanceCharges = totalDiscount > 0
                ?
                [
                    new GatewayAllowanceChargeInfo
                    {
                        ChargeIndicator = false,
                        SequenceNumeric = 1,
                        MultiplierFactorNumeric = line.InvoiceDiscountShare == 0
                            ? line.DiscountRate / 100m
                            : line.GrossAmount == 0
                                ? 0
                                : Math.Round(totalDiscount / line.GrossAmount, 6),
                        Amount = totalDiscount,
                        BaseAmount = line.GrossAmount
                    }
                ]
                : [],
            LineTotalAmount = line.NetAmount,
            Note = string.IsNullOrWhiteSpace(line.Note) ? null : line.Note.Trim(),
            Taxes = taxes
        };
    }

    private static GatewayPaymentMeansInfo? ToPaymentMeans(InvoiceDocument document)
    {
        if (string.IsNullOrWhiteSpace(document.PaymentIban) && string.IsNullOrWhiteSpace(document.PaymentMeansCode))
        {
            return null;
        }

        return new GatewayPaymentMeansInfo
        {
            PaymentMeansCode = document.PaymentMeansCode ?? (!string.IsNullOrWhiteSpace(document.PaymentIban) ? "42" : "1"),
            DueDate = document.PaymentDueDate is { } due
                ? DateTime.SpecifyKind((due + TurkeyOffset).Date, DateTimeKind.Unspecified)
                : null,
            PayeeFinancialAccountId = document.PaymentIban,
            PaymentNote = document.PaymentNote
        };
    }

    private static List<string> ToInvoiceNotes(InvoiceDocument document)
    {
        var notes = new List<string>();
        if (!string.IsNullOrWhiteSpace(document.Notes))
        {
            notes.Add(document.Notes.Trim());
        }

        if (document.ReplacesDespatch)
        {
            notes.Add(ReplacesDespatchNote);
        }

        return notes;
    }

    private static GatewayPartyInfo ToSellerParty(SellerParty seller, string taxNumber)
    {
        var identifiers = new List<GatewayPartyIdentifier>
        {
            new(taxNumber.Length == 11 ? "TCKN" : "VKN", taxNumber)
        };
        if (!string.IsNullOrWhiteSpace(seller.MersisNo))
        {
            identifiers.Add(new GatewayPartyIdentifier("MERSISNO", seller.MersisNo.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(seller.TradeRegisterNo))
        {
            identifiers.Add(new GatewayPartyIdentifier("TICARETSICILNO", seller.TradeRegisterNo.Trim()));
        }

        return new GatewayPartyInfo
        {
            Identifiers = identifiers,
            Name = seller.Name,
            TaxOffice = seller.TaxOffice,
            Address = new GatewayAddressInfo
            {
                StreetName = seller.AddressLine,
                CitySubdivision = seller.District,
                City = seller.City,
                CountryCode = "TR"
            },
            Contact = new GatewayContactInfo
            {
                Email = seller.Email,
                Telephone = seller.Phone,
                WebSite = seller.Website
            },
            Person = taxNumber.Length == 11 ? SplitPersonName(seller.Name) : null
        };
    }

    private static GatewayPartyInfo ToParty(InvoiceDocumentParty party, string taxNumber, string? endpointId) =>
        new()
        {
            Identifiers = [new GatewayPartyIdentifier(taxNumber.Length == 11 ? "TCKN" : "VKN", taxNumber)],
            Name = party.Name,
            TaxOffice = party.TaxOffice,
            EndpointId = string.IsNullOrWhiteSpace(endpointId) ? null : endpointId.Trim(),
            Address = ToAddress(party),
            Contact = new GatewayContactInfo
            {
                Email = party.Email,
                Telephone = party.Phone
            },
            Person = taxNumber.Length == 11 ? SplitPersonName(party.Name) : null
        };

    private static GatewayAddressInfo ToAddress(InvoiceDocumentParty party, string? postalCode = null) =>
        new()
        {
            StreetName = party.AddressLine,
            CitySubdivision = party.District,
            City = party.City,
            PostalCode = postalCode,
            CountryCode = ToCountryCode(party.Country)
        };

    private static string ToCountryCode(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return "TR";
        }

        var trimmed = country.Trim();
        return trimmed.ToUpper(CultureInfo.GetCultureInfo("tr-TR")) is "TÜRKİYE" or "TURKIYE" or "TURKEY" or "TR"
            ? "TR"
            : trimmed;
    }

    private static GatewayPersonInfo SplitPersonName(string name)
    {
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => new GatewayPersonInfo { FirstName = ".", LastName = "." },
            1 => new GatewayPersonInfo { FirstName = parts[0], LastName = "." },
            _ => new GatewayPersonInfo { FirstName = string.Join(' ', parts[..^1]), LastName = parts[^1] }
        };
    }

    private static string RequireSeller(SellerParty seller)
    {
        var taxNumber = seller.TaxNumber?.Trim();
        var missing = new List<string>();
        if (!IsTenOrElevenDigits(taxNumber))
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
            : throw new IntegratorRejectedException($"Gönderici firma bilgileri eksik: {string.Join(", ", missing)}.");
    }

    private static bool IsTenOrElevenDigits(string? value) =>
        value?.Trim() is { Length: 10 or 11 } trimmed && trimmed.All(char.IsAsciiDigit);

    private static string Profile(DocumentScenario scenario) => scenario switch
    {
        DocumentScenario.Basic => "TEMELFATURA",
        DocumentScenario.Commercial => "TICARIFATURA",
        DocumentScenario.PassengerAccompanied => "YOLCUBERABERFATURA",
        DocumentScenario.Export => "IHRACAT",
        DocumentScenario.Public => "KAMU",
        DocumentScenario.EArchive => "EARSIVFATURA",
        _ => "TEMELFATURA"
    };

    private static string InvoiceType(DocumentInvoiceKind kind) => kind switch
    {
        DocumentInvoiceKind.Sale => "SATIS",
        DocumentInvoiceKind.Return => "IADE",
        DocumentInvoiceKind.Withholding => "TEVKIFAT",
        DocumentInvoiceKind.Exception => "ISTISNA",
        DocumentInvoiceKind.SpecialBase => "OZELMATRAH",
        DocumentInvoiceKind.ExportRegistered => "IHRACKAYITLI",
        _ => "SATIS"
    };
}
