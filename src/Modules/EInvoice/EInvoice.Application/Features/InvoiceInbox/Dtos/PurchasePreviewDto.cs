namespace EInvoice.Application.Features.InvoiceInbox.Dtos;

public record PurchasePreviewSupplier(string? TaxNumber, string? Name, string? TaxOffice, string? City, string? District,
    string? AddressLine, string? Email, string? Phone);

public record PurchasePreviewLine(int LineNumber, string? ProductCode, string Description, string UnitCode, decimal Quantity,
    decimal UnitPrice, Guid? ProductId, bool NoProduct);

public record PurchasePreview(PurchasePreviewSupplier Supplier, IReadOnlyList<PurchasePreviewLine> Lines);
