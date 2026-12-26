using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

/// <summary>What a caller supplies for one commercial receipt line; amounts are always computed, never accepted.</summary>
public sealed record CommercialReceiptLineData(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    string? ProductCode = null,
    string? UnitCode = null,
    decimal DiscountRate = 0,
    IReadOnlyList<LineDiscount>? Discounts = null,
    string? Barcode = null,
    string? Note = null,
    Guid? WarehouseId = null);

/// <summary>One line item on a commercial or retail receipt; supports both VAT-excluded and VAT-included pricing.</summary>
public class CommercialReceiptLine : ICompanyEntity
{
    public const string DefaultUnitCode = InvoiceLine.DefaultUnitCode;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ReceiptId { get; private set; }

    public int LineNumber { get; private set; }
    public Guid? ProductId { get; private set; }
    /// <summary>Optional per-line warehouse override; null falls back to the receipt's warehouse.</summary>
    public Guid? WarehouseId { get; private set; }
    public string? ProductCode { get; private set; }
    public string? Barcode { get; private set; }
    public string Description { get; private set; } = null!;
    public string UnitCode { get; private set; } = DefaultUnitCode;
    public decimal Quantity { get; private set; }
    /// <summary>Entered unit price: net of VAT when PriceMode is VatExcluded, gross inclusive when VatIncluded.</summary>
    public decimal UnitPrice { get; private set; }
    public decimal DiscountRate { get; private set; }
    public List<LineDiscount> Discounts { get; private set; } = new();
    public decimal VatRate { get; private set; }
    public string? Note { get; private set; }

    /// <summary>Quantity * UnitPrice in the receipt's PriceMode, before discounts.</summary>
    public decimal GrossAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    /// <summary>This line's share of the receipt-level discount, set by the receipt aggregate.</summary>
    public decimal ReceiptDiscountShare { get; private set; }
    /// <summary>VAT base (always net of VAT and after all discounts).</summary>
    public decimal NetAmount { get; private set; }
    public decimal VatAmount { get; private set; }
    /// <summary>VAT-inclusive line total after all discounts (NetAmount + VatAmount).</summary>
    public decimal LineTotal { get; private set; }

    /// <summary>Gross minus the line's own discount: basis used to distribute the receipt-level discount.</summary>
    public decimal DiscountedAmount => GrossAmount - DiscountAmount;

    /// <summary>Net unit price used when converting to an official VAT-excluded Invoice line.</summary>
    public decimal EffectiveNetUnitPrice(PriceMode priceMode)
    {
        if (Quantity <= 0m)
        {
            return 0m;
        }

        if (priceMode == PriceMode.VatExcluded && ReceiptDiscountShare == 0m && Discounts.Count == 0)
        {
            return UnitPrice;
        }

        if (priceMode == PriceMode.VatIncluded && ReceiptDiscountShare == 0m && Discounts.Count == 0)
        {
            return Math.Round(UnitPrice / (1m + VatRate / 100m), 4, MidpointRounding.AwayFromZero);
        }

        return Math.Round(NetAmount / Quantity, 4, MidpointRounding.AwayFromZero);
    }

    private CommercialReceiptLine() { }

    public CommercialReceiptLine(Guid id, Guid receiptId, int lineNumber, PriceMode priceMode, CommercialReceiptLineData data)
    {
        Guard.Against(lineNumber < 1, "Kalem numarası pozitif olmalı.");
        Id = id;
        ReceiptId = receiptId;
        LineNumber = lineNumber;
        Apply(priceMode, data);
    }

    private void Apply(PriceMode priceMode, CommercialReceiptLineData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Description), "Kalem açıklaması gerekli.");
        Guard.Against(data.Quantity <= 0, "Miktar pozitif olmalı.");
        Guard.Against(data.UnitPrice < 0, "Birim fiyat negatif olamaz.");
        Guard.Against(data.VatRate is < 0 or > 100, "KDV oranı 0 ile 100 arasında olmalı.");
        Guard.Against(data.DiscountRate is < 0 or > 100, "İskonto oranı 0 ile 100 arasında olmalı.");

        ProductId = data.ProductId;
        WarehouseId = data.WarehouseId;
        ProductCode = Clean(data.ProductCode);
        Barcode = Clean(data.Barcode);
        Description = data.Description.Trim();
        UnitCode = Clean(data.UnitCode)?.ToUpperInvariant() ?? DefaultUnitCode;
        Quantity = data.Quantity;
        UnitPrice = data.UnitPrice;
        Discounts = ResolveDiscounts(data);
        VatRate = data.VatRate;
        Note = Clean(data.Note);
        Recalculate(priceMode);
    }

    private static List<LineDiscount> ResolveDiscounts(CommercialReceiptLineData data)
    {
        if (data.Discounts is { Count: > 0 })
        {
            var resolved = new List<LineDiscount>(data.Discounts.Count);
            foreach (var step in data.Discounts)
            {
                Guard.Against(!Enum.IsDefined(step.Type), "Bilinmeyen iskonto türü.");
                if (step.Type == DiscountType.Percentage)
                {
                    Guard.Against(step.Value is < 0 or > 100, "İskonto oranı 0 ile 100 arasında olmalı.");
                }
                else
                {
                    Guard.Against(step.Value < 0, "İskonto tutarı negatif olamaz.");
                }

                if (step.Value > 0)
                {
                    resolved.Add(step);
                }
            }

            return resolved;
        }

        if (data.DiscountRate > 0)
        {
            return [new LineDiscount(DiscountType.Percentage, data.DiscountRate)];
        }

        return [];
    }

    public void Recalculate(PriceMode priceMode)
    {
        GrossAmount = Round(Quantity * UnitPrice);

        var remaining = GrossAmount;
        var totalDiscount = 0m;
        foreach (var step in Discounts)
        {
            var stepAmount = step.Type == DiscountType.Percentage
                ? Round(remaining * step.Value / 100m)
                : Round(step.Value);
            totalDiscount += stepAmount;
            remaining -= stepAmount;
        }

        Guard.Against(totalDiscount > GrossAmount, "Kalem iskonto tutarı satır brüt tutarını aşamaz.");
        DiscountAmount = totalDiscount;
        DiscountRate = Discounts is [{ Type: DiscountType.Percentage, Value: var singleRate }]
            ? singleRate
            : GrossAmount > 0
                ? Round(DiscountAmount / GrossAmount * 100m)
                : 0m;

        var afterAllDiscounts = GrossAmount - DiscountAmount - ReceiptDiscountShare;
        if (priceMode == PriceMode.VatIncluded)
        {
            LineTotal = afterAllDiscounts;
            NetAmount = Round(LineTotal / (1m + VatRate / 100m));
            VatAmount = LineTotal - NetAmount;
        }
        else
        {
            NetAmount = afterAllDiscounts;
            VatAmount = Round(NetAmount * VatRate / 100m);
            LineTotal = NetAmount + VatAmount;
        }
    }

    internal void ApplyReceiptDiscount(decimal share, PriceMode priceMode)
    {
        Guard.Against(share < 0 || share > DiscountedAmount, "Fiş altı iskonto payı kalem tutarını aşamaz.");
        ReceiptDiscountShare = share;
        Recalculate(priceMode);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
