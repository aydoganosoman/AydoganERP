using Microsoft.EntityFrameworkCore;
using Orders.Contracts;
using Orders.Contracts.Enums;
using Orders.Infrastructure.Data;

namespace Orders.Infrastructure.Services;

public sealed class OrderLinkReader(OrdersDbContext db) : IOrderLinkReader
{
    public async Task<IReadOnlyList<LinkedOrderSummary>> GetLinkedOrdersForDocumentAsync(
        OrderTargetDocumentType targetType,
        Guid targetDocumentId,
        CancellationToken ct = default)
    {
        var map = await GetLinkedOrdersForDocumentsAsync(targetType, [targetDocumentId], ct);
        return map.TryGetValue(targetDocumentId, out var list) ? list : [];
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<LinkedOrderSummary>>> GetLinkedOrdersForDocumentsAsync(
        OrderTargetDocumentType targetType,
        IEnumerable<Guid> targetDocumentIds,
        CancellationToken ct = default)
    {
        var ids = targetDocumentIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, IReadOnlyList<LinkedOrderSummary>>();
        }

        var ownTransaction = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        try
        {
            var rows = await db.OrderDocumentLinks
                .AsNoTracking()
                .Where(l => l.TargetDocumentType == targetType && ids.Contains(l.TargetDocumentId))
                .Join(
                    db.Orders.AsNoTracking(),
                    l => l.OrderId,
                    o => o.Id,
                    (l, o) => new
                    {
                        l.TargetDocumentId,
                        Summary = new LinkedOrderSummary(l.OrderId, l.OrderNumber, l.OrderDate, o.Direction)
                    })
                .ToListAsync(ct);

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(ct);
            }

            return rows
                .GroupBy(r => r.TargetDocumentId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<LinkedOrderSummary>)g
                        .Select(x => x.Summary)
                        .DistinctBy(s => s.OrderId)
                        .OrderBy(s => s.OrderDate)
                        .ThenBy(s => s.OrderNumber)
                        .ToList());
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
