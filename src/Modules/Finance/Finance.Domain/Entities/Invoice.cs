using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

public class Invoice : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string? DocumentNumber { get; private set; }
    public InvoiceType InvoiceType { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string? CustomerName { get; private set; }
    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public decimal SubTotal { get; private set; }
    public decimal VatTotal { get; private set; }
    public decimal Total { get; private set; }
    public string? Notes { get; private set; }
    public List<InvoiceLine> Lines { get; private set; } = new();

    private Invoice() { }

    public static Invoice Create(InvoiceType type, DateTime invoiceDate, Guid? customerId,
        string? customerName, DateTime? dueDate = null, string? notes = null)
    {
        return new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceType = type,
            Status = InvoiceStatus.Draft,
            InvoiceDate = invoiceDate.Date,
            DueDate = dueDate?.Date,
            CustomerId = customerId,
            CustomerName = customerName?.Trim(),
            Notes = notes?.Trim()
        };
    }

    public void AddLine(Guid id, Guid? productId, string description,
        decimal quantity, decimal unitPrice, decimal vatRate)
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException("Lines can only be modified on a Draft invoice.");

        var line = new InvoiceLine(id, Id, productId, description, quantity, unitPrice, vatRate);
        Lines.Add(line);
        RecalculateTotals();
    }

    public void RemoveLine(Guid lineId)
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException("Lines can only be modified on a Draft invoice.");

        var line = Lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new InvalidOperationException($"Line {lineId} not found.");
        Lines.Remove(line);
        RecalculateTotals();
    }

    public void UpdateDetails(DateTime invoiceDate, Guid? customerId, string? customerName,
        DateTime? dueDate, string? notes)
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException("Only Draft invoices can be updated.");

        InvoiceDate = invoiceDate.Date;
        DueDate = dueDate?.Date;
        CustomerId = customerId;
        CustomerName = customerName?.Trim();
        Notes = notes?.Trim();
    }

    public void RecalculateTotals()
    {
        SubTotal = Math.Round(Lines.Sum(l => l.Quantity * l.UnitPrice), 2);
        VatTotal = Math.Round(Lines.Sum(l => l.Quantity * l.UnitPrice * l.VatRate / 100), 2);
        Total = Math.Round(SubTotal + VatTotal, 2);
    }

    public void Issue(string documentNumber)
    {
        if (Status != InvoiceStatus.Draft)
            throw new InvalidOperationException("Only Draft invoices can be issued.");
        if (string.IsNullOrWhiteSpace(documentNumber))
            throw new ArgumentException("Document number is required.", nameof(documentNumber));
        if (!Lines.Any())
            throw new InvalidOperationException("Cannot issue an invoice with no lines.");

        DocumentNumber = documentNumber.Trim();
        Status = InvoiceStatus.Issued;
    }

    public void Cancel()
    {
        if (Status == InvoiceStatus.Cancelled)
            throw new InvalidOperationException("Invoice is already cancelled.");
        Status = InvoiceStatus.Cancelled;
    }
}
