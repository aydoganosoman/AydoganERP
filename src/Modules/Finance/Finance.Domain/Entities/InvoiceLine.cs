using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>Carries its own tenant and company so row-level security can isolate it like its invoice.</summary>
public class InvoiceLine : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid InvoiceId { get; private set; }
    public Guid? ProductId { get; private set; }
    public string Description { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal VatRate { get; private set; }
    public decimal LineTotal { get; private set; }

    private InvoiceLine() { }

    public InvoiceLine(Guid id, Guid invoiceId, Guid? productId, string description,
        decimal quantity, decimal unitPrice, decimal vatRate)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));
        if (vatRate < 0 || vatRate > 100) throw new ArgumentException("VAT rate must be between 0 and 100.", nameof(vatRate));

        Id = id;
        InvoiceId = invoiceId;
        ProductId = productId;
        Description = description.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        VatRate = vatRate;
        Recalculate();
    }

    public void Recalculate()
    {
        LineTotal = Math.Round(Quantity * UnitPrice * (1 + VatRate / 100), 2);
    }

    public void Update(Guid? productId, string description, decimal quantity, decimal unitPrice, decimal vatRate)
    {
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        if (quantity <= 0) throw new ArgumentException("Quantity must be positive.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));
        if (vatRate < 0 || vatRate > 100) throw new ArgumentException("VAT rate must be between 0 and 100.", nameof(vatRate));

        ProductId = productId;
        Description = description.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        VatRate = vatRate;
        Recalculate();
    }
}
