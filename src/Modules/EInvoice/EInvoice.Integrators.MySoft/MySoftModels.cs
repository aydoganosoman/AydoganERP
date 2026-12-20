using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EInvoice.Integrators.MySoft;

// Wire models of MySoft's e-document REST API. Property names are the API's own.

internal sealed record MySoftResult<T>(T? Data, bool Succeed, string? Message, string? ErrorCode);

internal sealed record MySoftToken(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("expires_in")] int ExpiresIn);

// MySoft answers a send with a numeric invoiceId, though it is only ever carried as text.
internal sealed record MySoftSendResult(
    [property: JsonConverter(typeof(TextOrNumberConverter))] string? InvoiceId, string? InvoiceETTN, string? DocNo);

internal sealed class TextOrNumberConverter : JsonConverter<string?>
{
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? reader.GetInt64().ToString(CultureInfo.InvariantCulture)
            : reader.GetString();

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) => writer.WriteStringValue(value);
}

internal sealed record MySoftStatus(
    long Id,
    string? InvoiceETTN,
    string? DocNo,
    string? InvoiceStatusText,
    string? DeclineReason,
    string? EnvelopeIdentifier,
    int? EnvelopeStatusCode,
    string? EnvelopeStatusText);

internal sealed record MySoftGibAccount(string? GibAccountName, string? IdentifierNumber, List<MySoftGibAlias>? GibAccountAliasList);

internal sealed record MySoftGibAlias(string? Alias, int AliasType, int GibDocumentType, DateTime? AliasDeleteDate);

internal sealed class MySoftInvoiceRequest
{
    public bool IsCalculateByApi { get; init; }
    public int Id { get; init; } = -1;
    public string? ConnectorGuid { get; init; }
    public required string EDocumentType { get; init; }
    public required string Profile { get; init; }
    public required string InvoiceType { get; init; }
    public required string Ettn { get; init; }
    public required string Prefix { get; init; }
    public required string DocNo { get; init; }
    public required string DocDate { get; init; }
    public required string DocTime { get; init; }
    public required string CurrencyCode { get; init; }
    public decimal CurrencyRate { get; init; }
    public string SenderType { get; init; } = "ELEKTRONIK";
    public string? OrderNo { get; init; }
    public string? OrderDate { get; init; }
    public List<MySoftWaybillInfo> WaybillInfo { get; init; } = [];
    public string? BillingRefInvoiceNo { get; init; }
    public string? BillingRefInvoiceDate { get; init; }
    public List<MySoftNote> Notes { get; init; } = [];
    public string? PkAlias { get; init; }
    public required string ReferanceKey { get; init; }
    /// <summary>The issuing company's VKN, so an account that serves several companies sends from the right one.</summary>
    public string? TenantIdentifierNumber { get; init; }
    public string? PublicServicePayeeVKN { get; init; }
    public string? PublicServicePayeePartyName { get; init; }
    public string? PublicServicePayeeCountry { get; init; }
    public string? PublicServicePayeeCity { get; init; }
    public string? PublicServicePayeeCitysubdivision { get; init; }
    public List<MySoftPaymentMeans> PaymentMeans { get; init; } = [];
    public required MySoftAccount InvoiceAccount { get; init; }
    [JsonPropertyName("isAddPayableAmountString")]
    public bool IsAddPayableAmountString { get; init; } = true;
    public bool IsManuelCalculation { get; init; } = true;
    public required MySoftCalculation InvoiceCalculation { get; init; }
    public List<MySoftLine> InvoiceDetail { get; init; } = [];
}

internal sealed record MySoftNote(string Note);

/// <summary>The UBL of a received invoice with its envelope; only the zipped invoice is used.</summary>
internal sealed record MySoftInboxUbl(string? EnvelopeIdentifier, byte[]? InvoiceTypeStrAsZip);

internal sealed record MySoftWaybillInfo(string WaybillNo, string WaybillDate);

internal sealed record MySoftPaymentMeans(
    string PaymentMeansCode,
    string? PaymentChannelCode,
    MySoftFinancialAccount? PayeeFinancialAccount);

internal sealed record MySoftFinancialAccount(string CurrencyCode, string ID, string PaymentNote);

internal sealed class MySoftAccount
{
    public required string VknTckn { get; init; }
    public required string AccountName { get; init; }
    public string? TaxOfficeName { get; init; }
    public required string CountryName { get; init; }
    public required string CityName { get; init; }
    public required string CitySubdivision { get; init; }
    public string? StreetName { get; init; }
    public string? Email1 { get; init; }
    public string? Telephone1 { get; init; }
    public MySoftPerson? PersonInfo { get; init; }
}

internal sealed record MySoftPerson(string FirstName, string FamilyName);

internal sealed record MySoftCalculation(
    decimal LineExtensionAmount,
    decimal TaxExclusiveAmount,
    decimal TaxInclusiveAmount,
    decimal AllowanceTotalAmount,
    decimal PayableAmount,
    decimal PayableRoundingAmount = 0);

internal sealed class MySoftLine
{
    public string? ProductCode { get; init; }
    public required string ProductName { get; init; }
    public string? Note { get; init; }
    public required string UnitCode { get; init; }
    public decimal Qty { get; init; }
    public decimal UnitPriceTra { get; init; }
    public decimal AmtTra { get; init; }
    public decimal VatRate { get; init; }
    public decimal AmtVatTra { get; init; }
    public decimal TaxableAmtTra { get; init; }
    public string? TaxExemptionReasonCode { get; init; }
    public string? TaxExemptionReasonName { get; init; }
    public string? WithholdingTaxTypeCode { get; init; }
    public int? WithholdingTaxPercentage { get; init; }
    public decimal? WithholdingTaxableAmount { get; init; }
    public decimal? WithholdingTaxAmount { get; init; }

    /// <summary>AmtTra is the gross amount; the discount below is taken off it.</summary>
    public bool IsSubtractDiscountFromAmtTra { get; init; } = true;

    public List<MySoftAllowance> AllowanceCharge { get; init; } = [];
}

internal sealed record MySoftAllowance(
    bool ChargeIndicator,
    decimal MultiplierFactorNumeric,
    int SequenceNumeric,
    decimal Amount,
    decimal BaseAmount);

/// <summary>The inbox list request. AfterValue is the last Id read, for the next page.</summary>
internal sealed record MySoftInboxQuery(
    string StartDate,
    string EndDate,
    string? PkAlias,
    bool IsUseDocDate,
    int CessionStatus,
    long AfterValue,
    int Limit,
    string? TenantIdentifierNumber);

internal sealed record MySoftInboxItem(
    long Id,
    string? Profile,
    string? InvoiceStatusText,
    string? InvoiceType,
    string? Ettn,
    string? DocNo,
    string? DocDate,
    string? VknTckn,
    string? AccountName,
    decimal TaxExclusiveAmount,
    decimal TaxTotalTra,
    decimal PayableAmount,
    string? CurrencyCode,
    decimal CurrencyRate,
    string? CreateDate);

internal sealed record MySoftInboxStatus(
    long Id,
    string? InvoiceETTN,
    string? DocNo,
    string? InvoiceStatusText,
    int? EnvelopeStatusCode,
    string? EnvelopeStatusText);

internal sealed record MySoftName(string? Name);

internal sealed record MySoftCountry(string Code, string Name);

/// <summary>An e-despatch advice for api/DespatchOutbox/despatchOutbox, as MySoft's despatch outbox takes it.</summary>
internal sealed class MySoftDespatchRequest
{
    public string EDespatchType { get; init; } = "SEVK";
    public required string Prefix { get; init; }
    public required string Ettn { get; init; }
    public string? ConnectorGuid { get; init; }
    public required string DocNo { get; init; }
    public required string DocDate { get; init; }
    public required string DocTime { get; init; }
    public required string ActualReferalDate { get; init; }
    public required string ActualReferalTime { get; init; }
    public string CurrencyCode { get; init; } = "TRY";
    public double CurrencyRate { get; init; } = 1;
    public string? PkAlias { get; init; }
    public bool IsSaveAsDraft { get; init; }
    public bool IsNotControlSchemaSchematron { get; init; }
    public required string ReferanceKey { get; init; }
    public string? TenantIdentifierNumber { get; init; }
    public required MySoftDespatchAccount DeliveryAccount { get; init; }
    public MySoftDespatchParty? CargoAccount { get; init; }
    public required MySoftDespatchAddress DeliveryAddress { get; init; }
    public string? DriverIdentifierNumber { get; init; }
    public string? DriverName { get; init; }
    public string? DriverSurname { get; init; }
    public string? LisancePlate { get; init; }
    public string? TrailerNo { get; init; }
    public List<MySoftNote> Notes { get; init; } = [];
    public List<MySoftDespatchLine> DespatchDetail { get; init; } = [];
}

internal sealed record MySoftDespatchAccount(
    string AccountName,
    string IdentifierNumber,
    MySoftName City,
    MySoftCountry Country,
    string CitySubdivision,
    MySoftName TaxOffice,
    string? Email1,
    string? StreetName);

internal sealed record MySoftDespatchParty(
    string AccountName,
    string IdentifierNumber,
    MySoftName City,
    MySoftCountry Country,
    string CitySubdivision);

internal sealed record MySoftDespatchAddress(MySoftName City, MySoftCountry Country, string CitySubdivision, string? StreetName,
    string? PostalCode = null);

internal sealed record MySoftDespatchProduct(string? ProductCode, string ProductName);

internal sealed record MySoftDespatchLine(
    MySoftDespatchProduct Product,
    string UnitCode,
    decimal Qty,
    decimal? UnitPriceTra,
    decimal? AmtTra,
    string CurrencyCode);

internal sealed record MySoftDespatchSendResult(string? DespatchETTN, string? DocNo);

internal sealed record MySoftDespatchStatus(
    long Id,
    string? DespatchETTN,
    string? DocNo,
    string? DespatchStatusText,
    string? EnvelopeIdentifier,
    int EnvelopeStatusCode,
    string? EnvelopeStatusText);

internal sealed record MySoftDespatchInboxQuery(string StartDate, string EndDate, string? PkAlias, bool IsUseDocDate,
    long AfterValue, int Limit, string? TenantIdentifierNumber);

internal sealed record MySoftDespatchInboxItem(long Id, string? DespatchStatusText, string? Ettn, string? DocNo, string? DocDate,
    string? VknTckn, string? AccountName, string? CreateDate);

internal sealed record MySoftDespatchInboxUbl(string? EnvelopeIdentifier, byte[]? DespatchAdviceTypeStrAsZip);

/// <summary>A receipt advice for api/ReceiptOutbox/receiptOutbox; MySoft writes and numbers its UBL.</summary>
internal sealed record MySoftReceiptRequest(string DespatchEttn, string Ettn, string DocDate, string DocTime,
    string ActualDeliveryDate, string ActualDeliveryTime, string? Note, string ReceiptAdviceTypeCode, string ReferanceKey,
    string? TenantIdentifierNumber, List<MySoftReceiptLine> DetailList);

internal sealed record MySoftReceiptLine(int LineNumber, decimal ReceivedQuantity, decimal OversupplyQuantity,
    decimal RejectedQuantity, decimal ShortQuantity, string? RejectReason, string ItemName, string UnitIsoCode);

internal sealed record MySoftReceiptResult(string? ReceiptETTN, string? DocNo);
