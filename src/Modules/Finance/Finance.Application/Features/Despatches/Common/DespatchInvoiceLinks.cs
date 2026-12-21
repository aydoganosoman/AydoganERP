using Finance.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Despatches.Common;

/// <summary>Frees the despatches billed on an invoice that is cancelled, so they can be billed again.</summary>
public static class DespatchInvoiceLinks
{
    public static async Task ReleaseAsync(IFinanceDbContext db, Guid invoiceId, CancellationToken cancellationToken)
    {
        var despatches = await db.Despatches.Where(d => d.InvoiceId == invoiceId).ToListAsync(cancellationToken);
        despatches.ForEach(d => d.ClearInvoice());
    }
}
