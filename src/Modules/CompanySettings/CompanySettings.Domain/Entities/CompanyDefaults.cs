using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Domain.Entities;

/// <summary>
/// What a company's new invoices, despatches and product cards open with. A company without a row uses
/// <see cref="Standard"/>; nothing stored here changes a saved document
/// (the stock setting only governs documents issued after it is changed).
/// </summary>
public partial class CompanyDefaults : ICompanyEntity
{
    public const decimal StandardVatRate = 20;
    public const string StandardUnitCode = "C62";
    public const int MaxDueDays = 365;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public decimal VatRate { get; private set; }
    public bool PriceIncludesVat { get; private set; }
    public string UnitCode { get; private set; } = StandardUnitCode;
    public string Currency { get; private set; } = CurrencyCodes.Default;
    public DefaultInvoiceScenario InvoiceScenario { get; private set; }
    public int? SalesDueDays { get; private set; }

    /// <summary>Whether issuing or cancelling an invoice or despatch moves stock. On for a company that has not chosen.</summary>
    public bool StockFollowsDocuments { get; private set; } = true;

    /// <summary>How the inventory module reacts when a stock movement would go below zero.</summary>
    public NegativeStockPolicy NegativeStockPolicy { get; private set; } = NegativeStockPolicy.Warn;

    /// <summary>The company's GS1 prefix for generated EAN-13 and carton barcodes; null uses the internal-use range.</summary>
    public string? Ean13Prefix { get; private set; }

    public string? LogoObjectKey { get; private set; }
    public string? LogoFileName { get; private set; }
    public string? LogoContentType { get; private set; }

    private CompanyDefaults() { }

    public CompanyDefaults(Guid id)
    {
        Id = id;
        VatRate = StandardVatRate;
        UnitCode = StandardUnitCode;
        Currency = CurrencyCodes.Default;
        InvoiceScenario = DefaultInvoiceScenario.Basic;
    }

    /// <summary>The defaults of a company that has not set any.</summary>
    public static CompanyDefaults Standard() => new(Guid.Empty);

    public void Update(
        decimal vatRate,
        bool priceIncludesVat,
        string unitCode,
        string currency,
        DefaultInvoiceScenario invoiceScenario,
        int? salesDueDays,
        bool stockFollowsDocuments = true,
        string? ean13Prefix = null,
        NegativeStockPolicy negativeStockPolicy = NegativeStockPolicy.Warn
    )
    {
        var unit = unitCode?.Trim().ToUpperInvariant() ?? "";
        var prefix = string.IsNullOrWhiteSpace(ean13Prefix) ? null : ean13Prefix.Trim();
        Guard.Against(prefix is not null && (prefix.Length > 10 || !prefix.All(char.IsAsciiDigit)), "EAN-13 öneki en fazla 10 haneli bir sayı olmalı.");
        Guard.Against(vatRate is < 0 or > 100, "Varsayılan KDV oranı 0 ile 100 arasında olmalı.");
        Guard.Against(!UnitCodePattern().IsMatch(unit), "Varsayılan birim kodu 1-10 harf ya da rakamdan oluşmalı.");
        var normalizedCurrency = CurrencyCodes.Normalize(currency);
        Guard.Against(!Enum.IsDefined(invoiceScenario), "Varsayılan fatura senaryosu Temel ya da Ticari olmalı.");
        Guard.Against(salesDueDays is < 0 or > MaxDueDays, $"Varsayılan satış vadesi 0 ile {MaxDueDays} gün arasında olmalı.");
        Guard.Against(!Enum.IsDefined(negativeStockPolicy), "Geçersiz eksi stok politikası.");

        VatRate = vatRate;
        PriceIncludesVat = priceIncludesVat;
        UnitCode = unit;
        Currency = normalizedCurrency;
        InvoiceScenario = invoiceScenario;
        SalesDueDays = salesDueDays;
        StockFollowsDocuments = stockFollowsDocuments;
        Ean13Prefix = prefix;
        NegativeStockPolicy = negativeStockPolicy;
    }

    public void SetLogo(string objectKey, string fileName, string contentType)
    {
        Guard.Against(string.IsNullOrWhiteSpace(objectKey), "Logo depolama anahtarı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(fileName), "Logo dosya adı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(contentType), "Logo içerik türü boş olamaz.");

        LogoObjectKey = objectKey.Trim();
        LogoFileName = fileName.Trim();
        LogoContentType = contentType.Trim();
    }

    public void ClearLogo()
    {
        LogoObjectKey = null;
        LogoFileName = null;
        LogoContentType = null;
    }

    [GeneratedRegex("^[A-Z0-9]{1,10}$")]
    private static partial Regex UnitCodePattern();
}
