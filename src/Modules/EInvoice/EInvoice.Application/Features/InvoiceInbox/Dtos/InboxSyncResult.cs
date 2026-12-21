namespace EInvoice.Application.Features.InvoiceInbox.Dtos;

/// <param name="Busy">Another sync of this company's inbox was running; nothing was read.</param>
/// <param name="DespatchesAdded">Received e-despatches seen for the first time.</param>
public record InboxSyncResult(int Added, int Updated, bool Busy, int DespatchesAdded = 0);
