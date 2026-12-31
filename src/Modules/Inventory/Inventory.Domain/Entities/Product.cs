using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

/// <summary>The editable fields of a product card; the code (SKU) and opening stock are set only at creation.</summary>
public sealed record ProductData(
    string Name,
    string UnitCode = Product.DefaultUnitCode,
    decimal SalesPrice = 0,
    decimal PurchasePrice = 0,
    string Currency = CurrencyCodes.Default,
    bool PriceIncludesVat = false,
    decimal PurchaseVatRate = Product.DefaultVatRate,
    decimal SalesVatRate = Product.DefaultVatRate,
    string? VatExemptionCode = null,
    string? WithholdingCode = null,
    string? Name2 = null,
    string? Description = null,
    string? Brand = null,
    string? Gtip = null,
    ProductType ProductType = ProductType.Goods,
    Guid? CategoryId = null,
    bool TrackSerial = false,
    bool TrackLot = false,
    Guid? BrandId = null,
    string? OriginCountryCode = null,
    string? OriginCountryName = null
);

public partial class Product : ICompanyEntity
{
    /// <summary>UN/ECE Rec 20 code for "piece" (adet), the GİB default.</summary>
    public const string DefaultUnitCode = "C62";

    /// <summary>The general VAT rate in Türkiye.</summary>
    public const decimal DefaultVatRate = 20;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;

    /// <summary>A second name, e.g. the supplier's or a foreign-language name.</summary>
    public string? Name2 { get; private set; }
    public string Sku { get; private set; } = null!;
    public string? Description { get; private set; }

    /// <summary>UN/ECE Rec 20 unit code as GİB expects on e-documents (C62, KGM, LTR...).</summary>
    public string UnitCode { get; private set; } = DefaultUnitCode;
    public ProductType ProductType { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public string? Brand { get; private set; }

    /// <summary>Gümrük tarife istatistik pozisyonu, up to 12 digits without separators.</summary>
    public string? Gtip { get; private set; }

    /// <summary>ISO 3166-1 alpha-2 origin country code (e.g. TR, DE, CN); null for services.</summary>
    public string? OriginCountryCode { get; private set; }

    /// <summary>Turkish display name snapshot of the origin country; null for services.</summary>
    public string? OriginCountryName { get; private set; }
    public decimal PurchasePrice { get; private set; }
    public decimal SalesPrice { get; private set; }
    public string Currency { get; private set; } = CurrencyCodes.Default;

    /// <summary>True when the prices above already contain VAT.</summary>
    public bool PriceIncludesVat { get; private set; }
    public decimal PurchaseVatRate { get; private set; }
    public decimal SalesVatRate { get; private set; }

    /// <summary>GİB VAT exemption reason code; only meaningful when the sales VAT rate is 0.</summary>
    public string? VatExemptionCode { get; private set; }

    /// <summary>GİB withholding (tevkifat) code applied by default on sales.</summary>
    public string? WithholdingCode { get; private set; }
    public bool TrackSerial { get; private set; }
    public bool TrackLot { get; private set; }
    /// <summary>On hand, in the base unit; fractions are allowed (kilograms, metres).</summary>
    public decimal StockQuantity { get; private set; }
    public bool IsActive { get; private set; }

    private Product() { }

    public Product(Guid id, string sku, ProductData data, decimal stockQuantity = 0)
    {
        Guard.Against(string.IsNullOrWhiteSpace(sku), "Stok kodu boş olamaz.");
        Guard.Against(stockQuantity < 0, "Başlangıç stoğu negatif olamaz.");

        Id = id;
        Sku = sku.Trim().ToUpperInvariant();
        StockQuantity = stockQuantity;
        IsActive = true;
        Apply(data);
    }

    /// <summary>Shorthand for a goods card with only a name and a sales price.</summary>
    public Product(Guid id, string name, string sku, decimal salesPrice, decimal stockQuantity)
        : this(id, sku, new ProductData(name, SalesPrice: salesPrice), stockQuantity) { }

    public void Update(ProductData data) => Apply(data);

    public void SetActive(bool isActive) => IsActive = isActive;

    public void ClearBrandId() => BrandId = null;

    /// <summary>Sets the origin country code and name snapshot, clearing both for service cards.</summary>
    public void SetOriginCountry(string? code, string? name)
    {
        if (ProductType == ProductType.Service)
        {
            OriginCountryCode = null;
            OriginCountryName = null;
            return;
        }

        var normalized = Clean(code)?.ToUpperInvariant();
        Guard.Against(
            normalized is not null && !OriginCountryCodePattern().IsMatch(normalized),
            "Menşei ülke kodu 2 harfli ISO kodu olmalıdır (ör. TR)."
        );

        OriginCountryCode = normalized;
        OriginCountryName = normalized is null ? null : Clean(name);
    }

    public void UpdatePrice(decimal newPrice)
    {
        Guard.Against(newPrice < 0, "Satış fiyatı negatif olamaz.");
        SalesPrice = newPrice;
    }

    /// <summary>
    /// Changes the stock by the given base-unit quantity. Stock may go negative: goods are often sold before the
    /// purchase is booked, so a shortage is shown rather than refused.
    /// </summary>
    public void AdjustStock(decimal quantity) => StockQuantity += quantity;

    private void Apply(ProductData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Name), "Ürün adı boş olamaz.");
        Guard.Against(data.PurchasePrice < 0, "Alış fiyatı negatif olamaz.");
        Guard.Against(data.SalesPrice < 0, "Satış fiyatı negatif olamaz.");
        var currency = CurrencyCodes.Normalize(data.Currency);
        Guard.Against(!Enum.IsDefined(data.ProductType), "Ürün türü geçersiz.");
        Guard.Against(data.PurchaseVatRate is < 0 or > 100, "Alış KDV oranı 0 ile 100 arasında olmalı.");
        Guard.Against(data.SalesVatRate is < 0 or > 100, "Satış KDV oranı 0 ile 100 arasında olmalı.");

        var unitCode = Clean(data.UnitCode)?.ToUpperInvariant() ?? DefaultUnitCode;
        Guard.Against(!CodePattern().IsMatch(unitCode), "Birim kodu geçersiz.");

        var exemption = Clean(data.VatExemptionCode);
        Guard.Against(
            exemption is not null && data.SalesVatRate != 0,
            "KDV istisna kodu yalnızca satış KDV oranı %0 iken girilebilir."
        );
        Guard.Against(
            exemption is not null && !TaxCodePattern().IsMatch(exemption),
            "KDV istisna kodu 3 haneli bir sayı olmalı."
        );

        var withholding = Clean(data.WithholdingCode);
        Guard.Against(
            withholding is not null && !TaxCodePattern().IsMatch(withholding),
            "Tevkifat kodu 3 haneli bir sayı olmalı."
        );

        var gtip = Clean(data.Gtip)?.Replace(".", "").Replace(" ", "");
        Guard.Against(gtip is not null && !GtipPattern().IsMatch(gtip), "GTİP en fazla 12 haneli bir sayı olmalı.");

        Guard.Against(
            data.ProductType == ProductType.Service && (data.TrackSerial || data.TrackLot),
            "Hizmet kartlarında seri veya lot takibi yapılamaz."
        );

        Name = data.Name.Trim();
        Name2 = Clean(data.Name2);
        Description = Clean(data.Description);
        UnitCode = unitCode;
        ProductType = data.ProductType;
        CategoryId = data.CategoryId;
        BrandId = data.BrandId == Guid.Empty ? null : data.BrandId;
        Brand = Clean(data.Brand);
        // A service does not cross customs, so it carries no tariff code or origin country.
        Gtip = data.ProductType == ProductType.Service ? null : gtip;
        SetOriginCountry(data.OriginCountryCode, data.OriginCountryName);
        PurchasePrice = data.PurchasePrice;
        SalesPrice = data.SalesPrice;
        Currency = currency;
        PriceIncludesVat = data.PriceIncludesVat;
        PurchaseVatRate = data.PurchaseVatRate;
        SalesVatRate = data.SalesVatRate;
        VatExemptionCode = exemption;
        WithholdingCode = withholding;
        TrackSerial = data.TrackSerial;
        TrackLot = data.TrackLot;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[A-Z0-9]{1,10}$")]
    private static partial Regex CodePattern();

    [GeneratedRegex("^[0-9]{3}$")]
    private static partial Regex TaxCodePattern();

    [GeneratedRegex("^[0-9]{1,12}$")]
    private static partial Regex GtipPattern();

    [GeneratedRegex("^[A-Z]{2}$")]
    private static partial Regex OriginCountryCodePattern();
}
