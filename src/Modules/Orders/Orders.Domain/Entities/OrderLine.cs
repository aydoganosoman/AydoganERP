using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Orders.Domain.Entities;

public class OrderLine : IBranchEntity
{
    public const int ProductCodeMaxLength = 64;
    public const int DescriptionMaxLength = 300;
    public const int UnitCodeMaxLength = 10;
    public const string DefaultUnitCode = "C62";

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OrderId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid? ProductId { get; private set; }
    public string? ProductCode { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string UnitCode { get; private set; } = DefaultUnitCode;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountRate { get; private set; }
    public decimal VatRate { get; private set; }
    public decimal LineSubTotal { get; private set; }
    public decimal LineDiscountAmount { get; private set; }
    public decimal LineVatAmount { get; private set; }
    public decimal LineTotal { get; private set; }
    public decimal DespatchedQuantity { get; private set; }
    public decimal InvoicedQuantity { get; private set; }

    [NotMapped]
    public decimal RemainingDespatchQuantity => Math.Max(0, Quantity - DespatchedQuantity);

    [NotMapped]
    public decimal RemainingInvoiceQuantity => Math.Max(0, Quantity - InvoicedQuantity);

    private OrderLine() { }

    public static OrderLine Create(
        Guid id,
        Guid tenantId,
        Guid companyId,
        Guid branchId,
        Guid orderId,
        int lineNumber,
        OrderLineSpec spec)
    {
        Guard.Against(lineNumber < 1, "Satır numarası en az 1 olmalıdır.");
        Guard.Against(spec.Quantity <= 0, "Satır miktarı sıfırdan büyük olmalıdır.");
        Guard.Against(spec.UnitPrice < 0, "Birim fiyat negatif olamaz.");
        Guard.Against(spec.DiscountRate is < 0 or > 100, "İskonto oranı 0 ile 100 arasında olmalıdır.");
        Guard.Against(spec.VatRate is < 0 or > 100, "KDV oranı 0 ile 100 arasında olmalıdır.");

        var description = spec.Description?.Trim() ?? string.Empty;
        Guard.Against(string.IsNullOrWhiteSpace(description), "Satır açıklaması zorunludur.");
        Guard.Against(description.Length > DescriptionMaxLength, $"Satır açıklaması en fazla {DescriptionMaxLength} karakter olabilir.");

        var productCode = string.IsNullOrWhiteSpace(spec.ProductCode) ? null : spec.ProductCode.Trim();
        Guard.Against(
            productCode is not null && productCode.Length > ProductCodeMaxLength,
            $"Ürün kodu en fazla {ProductCodeMaxLength} karakter olabilir.");

        var unitCode = string.IsNullOrWhiteSpace(spec.UnitCode) ? DefaultUnitCode : spec.UnitCode.Trim().ToUpperInvariant();
        Guard.Against(unitCode.Length > UnitCodeMaxLength, $"Birim kodu en fazla {UnitCodeMaxLength} karakter olabilir.");

        var quantity = decimal.Round(spec.Quantity, 4, MidpointRounding.AwayFromZero);
        var unitPrice = decimal.Round(spec.UnitPrice, 4, MidpointRounding.AwayFromZero);
        var discountRate = decimal.Round(spec.DiscountRate, 2, MidpointRounding.AwayFromZero);
        var vatRate = decimal.Round(spec.VatRate, 2, MidpointRounding.AwayFromZero);

        var lineSubTotal = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
        var lineDiscountAmount = decimal.Round(lineSubTotal * discountRate / 100m, 2, MidpointRounding.AwayFromZero);
        var netAmount = lineSubTotal - lineDiscountAmount;
        var lineVatAmount = decimal.Round(netAmount * vatRate / 100m, 2, MidpointRounding.AwayFromZero);
        var lineTotal = netAmount + lineVatAmount;

        return new OrderLine
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id,
            TenantId = tenantId,
            CompanyId = companyId,
            BranchId = branchId,
            OrderId = orderId,
            LineNumber = lineNumber,
            ProductId = spec.ProductId is { } pid && pid != Guid.Empty ? pid : null,
            ProductCode = productCode,
            Description = description,
            UnitCode = unitCode,
            Quantity = quantity,
            UnitPrice = unitPrice,
            DiscountRate = discountRate,
            VatRate = vatRate,
            LineSubTotal = lineSubTotal,
            LineDiscountAmount = lineDiscountAmount,
            LineVatAmount = lineVatAmount,
            LineTotal = lineTotal
        };
    }

    internal void AddDespatchedQuantity(decimal quantity)
    {
        Guard.Against(quantity <= 0, "Sevk edilen miktar sıfırdan büyük olmalıdır.");
        var rounded = decimal.Round(quantity, 4, MidpointRounding.AwayFromZero);
        Guard.Against(DespatchedQuantity + rounded > Quantity, "Sevk edilen toplam miktar sipariş miktarını aşamaz.");
        DespatchedQuantity += rounded;
    }

    internal void AddInvoicedQuantity(decimal quantity)
    {
        Guard.Against(quantity <= 0, "Faturalanan miktar sıfırdan büyük olmalıdır.");
        var rounded = decimal.Round(quantity, 4, MidpointRounding.AwayFromZero);
        Guard.Against(InvoicedQuantity + rounded > Quantity, "Faturalanan toplam miktar sipariş miktarını aşamaz.");
        InvoicedQuantity += rounded;
    }
}
