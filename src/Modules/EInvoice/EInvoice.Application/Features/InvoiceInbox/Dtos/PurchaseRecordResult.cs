namespace EInvoice.Application.Features.InvoiceInbox.Dtos;

/// <param name="Issued">False when the purchase invoice was kept as a draft, or had been recorded before.</param>
public record PurchaseRecordResult(Guid PurchaseInvoiceId, bool Issued, IReadOnlyList<string> Problems, IncomingInvoiceDto Invoice);
