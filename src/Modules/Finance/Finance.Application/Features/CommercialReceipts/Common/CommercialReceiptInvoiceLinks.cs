using Finance.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Common;

/// <summary>Frees commercial receipts linked to a cancelled draft invoice so they can be invoiced again.</summary>
public static class CommercialReceiptInvoiceLinks
{
    public static async Task ReleaseAsync(IFinanceDbContext db, Guid invoiceId, CancellationToken cancellationToken)
    {
        var receipts = await db.CommercialReceipts
            .Where(r => r.ConvertedInvoiceId == invoiceId)
            .ToListAsync(cancellationToken);

        foreach (var receipt in receipts)
        {
            receipt.ClearConvertedInvoice();
        }
    }
}
