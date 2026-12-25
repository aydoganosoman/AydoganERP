using EInvoice.Integrators.AydoganGateway.Enums;

namespace EInvoice.Integrators.AydoganGateway;

internal sealed record GatewayAdapterResult(
    bool Success,
    string? ExternalId = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    Dictionary<string, string>? RawResponse = null);

internal sealed record GatewayAdapterResult<T>(
    bool Success,
    T? Data = default,
    string? ErrorCode = null,
    string? ErrorMessage = null);

internal sealed class GatewayInvoicePayload
{
    public string ExternalRef { get; set; } = string.Empty;
    public string? DocumentType { get; set; }
    public string ProfileCode { get; set; } = string.Empty;
    public string InvoiceTypeCode { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string? SeriesPrefix { get; set; }
    public string Uuid { get; set; } = string.Empty;
    public GatewayDocumentReferenceInfo? BillingReference { get; set; }
    public DateTime IssueDate { get; set; }
    public TimeSpan? IssueTime { get; set; }
    public string DocumentCurrencyCode { get; set; } = "TRY";
    public string TaxCurrencyCode { get; set; } = "TRY";
    public decimal ExchangeRate { get; set; } = 1;
    public GatewayPartyInfo Seller { get; set; } = new();
    public GatewayPartyInfo Buyer { get; set; } = new();
    public GatewayPartyInfo? Payee { get; set; }
    public GatewayDocumentReferenceInfo? OrderReference { get; set; }
    public List<GatewayDocumentReferenceInfo> DespatchDocumentReferences { get; set; } = [];
    public GatewayDeliveryInfo? Delivery { get; set; }
    public GatewayPaymentMeansInfo? PaymentMeans { get; set; }
    public List<string> Notes { get; set; } = [];
    public List<GatewayInvoiceLinePayload> Lines { get; set; } = [];
    public GatewayInvoiceTotalsPayload Totals { get; set; } = new();
}

internal sealed class GatewayPartyInfo
{
    public List<GatewayPartyIdentifier> Identifiers { get; set; } = [];
    public string Name { get; set; } = string.Empty;
    public string? TaxOffice { get; set; }
    public string? EndpointId { get; set; }
    public GatewayAddressInfo? Address { get; set; }
    public GatewayContactInfo? Contact { get; set; }
    public GatewayPersonInfo? Person { get; set; }
}

internal sealed record GatewayPartyIdentifier(string SchemeId, string Value);

internal sealed class GatewayPersonInfo
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

internal sealed class GatewayAddressInfo
{
    public string? StreetName { get; set; }
    public string? CitySubdivision { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public string CountryCode { get; set; } = "TR";
}

internal sealed class GatewayContactInfo
{
    public string? Email { get; set; }
    public string? Telephone { get; set; }
    public string? WebSite { get; set; }
}

internal sealed class GatewayDocumentReferenceInfo
{
    public string Id { get; set; } = string.Empty;
    public DateTime? IssueDate { get; set; }
}

internal sealed class GatewayDeliveryInfo
{
    public string? DeliveryTermCode { get; set; }
    public string? TransportModeCode { get; set; }
    public GatewayAddressInfo? DeliveryAddress { get; set; }
}

internal sealed class GatewayPaymentMeansInfo
{
    public string PaymentMeansCode { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public string? PayeeFinancialAccountId { get; set; }
    public string? PaymentNote { get; set; }
}

internal sealed class GatewayInvoiceLinePayload
{
    public string LineId { get; set; } = string.Empty;
    public string? SellersItemIdentification { get; set; }
    public string? StandardItemIdentification { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public List<GatewayItemClassification> Classifications { get; set; } = [];
    public decimal Quantity { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal AllowanceTotalAmount { get; set; }
    public decimal ChargeTotalAmount { get; set; }
    public List<GatewayAllowanceChargeInfo> AllowanceCharges { get; set; } = [];
    public decimal LineTotalAmount { get; set; }
    public string? Note { get; set; }
    public List<GatewayTaxInfo> Taxes { get; set; } = [];
}

internal sealed class GatewayAllowanceChargeInfo
{
    public bool ChargeIndicator { get; set; }
    public int SequenceNumeric { get; set; } = 1;
    public decimal MultiplierFactorNumeric { get; set; }
    public decimal Amount { get; set; }
    public decimal BaseAmount { get; set; }
}

internal sealed record GatewayItemClassification(string ListId, string ItemClassificationCode);

internal sealed class GatewayTaxInfo
{
    public string TaxCategoryCode { get; set; } = string.Empty;
    public string TaxTypeCode { get; set; } = string.Empty;
    public string? TaxName { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public string? ExemptionReasonCode { get; set; }
    public string? ExemptionReasonText { get; set; }
    public string? WithholdingCode { get; set; }
}

internal sealed class GatewayInvoiceTotalsPayload
{
    public decimal LineExtensionAmount { get; set; }
    public decimal TaxExclusiveAmount { get; set; }
    public decimal TaxInclusiveAmount { get; set; }
    public decimal AllowanceTotalAmount { get; set; }
    public decimal ChargeTotalAmount { get; set; }
    public decimal PrepaidAmount { get; set; }
    public decimal PayableRoundingAmount { get; set; }
    public decimal PayableAmount { get; set; }
    public List<GatewayTaxInfo> TaxTotals { get; set; } = [];
}

internal sealed class GatewayDispatchPayload
{
    public string ExternalRef { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string? SeriesPrefix { get; set; }
    public string Uuid { get; set; } = string.Empty;
    public string ProfileCode { get; set; } = "TEMELIRSALIYE";
    public string DespatchTypeCode { get; set; } = "SEVK";
    public DateTime DocumentDate { get; set; }
    public DateTime? ActualDespatchDate { get; set; }
    public GatewayPartyInfo Seller { get; set; } = new();
    public GatewayPartyInfo Buyer { get; set; } = new();
    public GatewayAddressInfo? DeliveryAddress { get; set; }
    public GatewayDispatchTransportInfo Transport { get; set; } = new();
    public List<string> Notes { get; set; } = [];
    public List<GatewayDispatchLinePayload> Lines { get; set; } = [];
}

internal sealed class GatewayDispatchTransportInfo
{
    public string? CarrierTaxNumber { get; set; }
    public string? CarrierName { get; set; }
    public string? CarrierCity { get; set; }
    public string? CarrierDistrict { get; set; }
    public string? DriverName { get; set; }
    public string? DriverSurname { get; set; }
    public string? DriverIdNumber { get; set; }
    public string? VehiclePlate { get; set; }
    public string? TrailerPlate { get; set; }
}

internal sealed class GatewayDispatchLinePayload
{
    public string LineId { get; set; } = string.Empty;
    public string? ItemCode { get; set; }
    public string? Barcode { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string UnitCode { get; set; } = "C62";
    public decimal? UnitPrice { get; set; }
    public decimal? LineTotalAmount { get; set; }
    public string CurrencyCode { get; set; } = "TRY";
}

internal sealed record GatewayInvoiceStatusInfo(
    string? DocumentId,
    string? DocumentNo,
    GatewayEInvoiceStatus Status,
    string? StatusText,
    string? EnvelopeStatusCode,
    string? EnvelopeStatusText,
    string? DeclineReason = null,
    string? EnvelopeIdentifier = null,
    string? GtbRefNo = null,
    string? GtbGcbRegistryNo = null,
    string? GtbActualExportDate = null,
    int? TryCount = null);

internal sealed record GatewayGibAccountInfo(
    string? IdentifierNumber,
    string? Title,
    bool IsEInvoiceUser,
    DateTime? EInvoiceStartDate,
    DateTime? EWaybillStartDate,
    IReadOnlyList<GatewayGibAccountAliasInfo>? Aliases,
    string? UserType = null);

internal sealed record GatewayGibAccountAliasInfo(
    string? Alias,
    int AliasType,
    int DocumentType,
    DateTime? CreatedAt,
    DateTime? DeletedAt);

internal sealed record GatewayIncomingInvoiceSummary(
    string? DocumentId,
    string? Ettn,
    string? DocumentNo,
    DateTime? IssueDate,
    string? ProfileCode,
    string? InvoiceTypeCode,
    GatewayEInvoiceStatus Status,
    string? StatusText,
    string? SenderTaxNumber,
    string? SenderName,
    string? SenderAlias,
    string? ReceiverAlias,
    string? CurrencyCode,
    decimal? CurrencyRate,
    decimal? TaxExclusiveAmount,
    decimal? TaxTotalAmount,
    decimal? TaxInclusiveAmount,
    decimal? PayableAmount,
    decimal? LineExtensionAmount = null,
    decimal? AllowanceTotalAmount = null);

internal sealed record GatewayIncomingDespatchSummary(
    string? DocumentId,
    string? Ettn,
    string? DocumentNo,
    DateTime? IssueDate,
    DateTime? ActualDespatchDate,
    string? ProfileCode,
    string? DespatchTypeCode,
    GatewayEInvoiceStatus Status,
    string? StatusText,
    string? SenderTaxNumber,
    string? SenderName,
    string? SenderAlias,
    string? ReceiverAlias,
    decimal? LineExtensionAmount = null,
    decimal? PayableAmount = null);

internal sealed record GatewayIncomingDespatchPage(
    IReadOnlyList<GatewayIncomingDespatchSummary>? Items,
    string? NextCursor);

internal sealed record GatewayReceiptAdviceRequest(
    string LocalId,
    string DespatchEttn,
    DateTime DeliveredAtUtc,
    DateTime IssuedAtUtc,
    string? Note,
    string? CompanyTaxNumber,
    IReadOnlyList<GatewayReceiptAdviceLineRequest> Lines);

internal sealed record GatewayReceiptAdviceLineRequest(
    string LineId,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason,
    string ItemName,
    string UnitCode);

internal sealed record GatewayDespatchAnswerInfo(
    string? DocumentNo,
    Guid? Ettn,
    DateTime IssuedAtUtc,
    DateTime? DeliveredAtUtc,
    string? Note,
    IReadOnlyList<GatewayDespatchAnswerLineInfo>? Lines);

internal sealed record GatewayDespatchAnswerLineInfo(
    string? LineId,
    string? ItemName,
    string? UnitCode,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason);

internal sealed record GatewayEArchiveCancelRequest(DateTime CancelDate, string? CancelType, string? Note);

internal sealed record GatewayInvoiceRejectRequest(string Reason);
