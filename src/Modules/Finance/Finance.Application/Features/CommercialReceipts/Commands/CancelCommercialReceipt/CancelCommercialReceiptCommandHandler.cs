using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.Transactions.Common;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Commands.CancelCommercialReceipt;

public sealed class CancelCommercialReceiptCommandHandler : ICommandHandler<CancelCommercialReceiptCommand, bool>
{
    private readonly IFinanceDbContext _db;
    private readonly TimeProvider _time;

    public CancelCommercialReceiptCommandHandler(IFinanceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<bool> Handle(CancelCommercialReceiptCommand request, CancellationToken cancellationToken)
    {
        var receipt = await _db.CommercialReceipts
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CommercialReceipt), request.Id);

        var now = _time.GetUtcNow().UtcDateTime;
        receipt.Cancel(now, request.Reason);

        await CustomerLedgerPoster.PostCommercialReceiptCancelledAsync(_db, receipt, cancellationToken);

        var txIds = receipt.Payments.Select(p => p.TransactionId).Distinct().ToList();
        if (txIds.Count > 0)
        {
            var transactions = await _db.FinancialTransactions
                .Where(t => txIds.Contains(t.Id) && !t.IsReversed)
                .ToListAsync(cancellationToken);

            var reason = string.IsNullOrWhiteSpace(request.Reason)
                ? $"Fiş iptali: {receipt.ReceiptNumber}"
                : $"Fiş iptali ({receipt.ReceiptNumber}): {request.Reason.Trim()}";

            foreach (var tx in transactions)
            {
                await TransactionPostingService.PostReversalAsync(_db, tx, now, reason, cancellationToken);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
