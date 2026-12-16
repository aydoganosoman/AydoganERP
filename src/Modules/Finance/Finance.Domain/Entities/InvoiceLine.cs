using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>What a caller supplies for one line; amounts are always computed, never accepted.</summary>
public sealed record InvoiceLineData(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate,
    string? ProductCode = null,
    string? UnitCode = null,
    decimal DiscountRate = 0,
    string? VatExemptionCode = null,
    string? VatExemptionReason = null,
    string? WithholdingCode = null,
    decimal? WithholdingRate = null);

/// <summary>Carries its own tenant and company so row-level security can isolate it like its invoice.</summary>
public class InvoiceLine : ICompanyEntity
{
    /// <summary>UN/ECE Rec 20 code for "piece" (adet), the GİB default.</summary>
    public const string DefaultUnitCode = "C62";

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; private set; }

    /// <summary>1-based position on the invoice; e-documents print lines in this order.</summary>
    public int LineNumber { get; private set; }
    public Guid? ProductId { get; private set; }
    public string? ProductCode { get; private set; }
    public string Description { get; private set; } = null!;
    public string UnitCode { get; private set; } = DefaultUnitCode;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountRate { get; private set; }
    public decimal VatRate { get; private set; }
    public string? VatExemptionCode { get; private set; }
    public string? VatExemptionReason { get; private set; }
    public string? WithholdingCode { get; private set; }
    public decimal? WithholdingRate { get; private set; }

    /// <summary>Quantity × unit price, before discount.</summary>
    public decimal GrossAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    /// <summary>The VAT base: gross minus discount.</summary>
    public decimal NetAmount { get; private set; }
    public decimal VatAmount { get; private set; }
    /// <summary>The part of the VAT the buyer pays to the tax office instead of the seller.</summary>
    public decimal WithholdingAmount { get; private set; }
    /// <summary>Net plus VAT.</summary>
    public decimal LineTotal { get; private set; }

    private InvoiceLine() { }

    public InvoiceLine(Guid id, Guid invoiceId, int lineNumber, InvoiceLineData data)
    {
        Guard.Against(lineNumber < 1, "Line number must be positive.");
        Id = id;
        InvoiceId = invoiceId;
        LineNumber = lineNumber;
        Apply(data);
    }

    private void Apply(InvoiceLineData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Description), "Line description is required.");
        Guard.Against(data.Quantity <= 0, "Quantity must be positive.");
        Guard.Against(data.UnitPrice < 0, "Unit price cannot be negative.");
        Guard.Against(data.VatRate is < 0 or > 100, "VAT rate must be between 0 and 100.");
        Guard.Against(data.DiscountRate is < 0 or > 100, "Discount rate must be between 0 and 100.");

        var hasWithholding = !string.IsNullOrWhiteSpace(data.WithholdingCode);
        Guard.Against(hasWithholding && data.WithholdingRate is not (> 0 and <= 100),
            "A withholding code needs a rate between 0 and 100.");
        Guard.Against(!hasWithholding && data.WithholdingRate.HasValue, "A withholding rate needs a withholding code.");

        ProductId = data.ProductId;
        ProductCode = Clean(data.ProductCode);
        Description = data.Description.Trim();
        UnitCode = Clean(data.UnitCode)?.ToUpperInvariant() ?? DefaultUnitCode;
        Quantity = data.Quantity;
        UnitPrice = data.UnitPrice;
        DiscountRate = data.DiscountRate;
        VatRate = data.VatRate;
        VatExemptionCode = Clean(data.VatExemptionCode);
        VatExemptionReason = Clean(data.VatExemptionReason);
        WithholdingCode = hasWithholding ? data.WithholdingCode!.Trim() : null;
        WithholdingRate = hasWithholding ? data.WithholdingRate : null;
        Recalculate();
    }

    /// <summary>Each amount is rounded on the line, so invoice totals are exact sums of what is printed.</summary>
    public void Recalculate()
    {
        GrossAmount = Round(Quantity * UnitPrice);
        DiscountAmount = Round(GrossAmount * DiscountRate / 100);
        NetAmount = GrossAmount - DiscountAmount;
        VatAmount = Round(NetAmount * VatRate / 100);
        WithholdingAmount = WithholdingRate is { } rate ? Round(VatAmount * rate / 100) : 0;
        LineTotal = NetAmount + VatAmount;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
