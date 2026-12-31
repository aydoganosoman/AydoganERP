using Approvals.Contracts.Enums;
using Approvals.Contracts.Events;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Inbox;
using Inventory.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Orders.Infrastructure.Data;

namespace Orders.Infrastructure.Consumers;

public sealed class ApprovalCompletedConsumer(
    ITenantContext tenant,
    OrdersDbContext db,
    IStockReservationService? stockReservations = null)
    : IConsumer<ApprovalCompletedIntegrationEvent>
{
    public Task Consume(ConsumeContext<ApprovalCompletedIntegrationEvent> context)
    {
        var m = context.Message;
        if (m.DocumentType is not (ApprovalDocumentType.SalesQuote
            or ApprovalDocumentType.PurchaseQuote
            or ApprovalDocumentType.SalesOrder
            or ApprovalDocumentType.PurchaseOrder))
        {
            return Task.CompletedTask;
        }

        Enter(m.TenantId, m.CompanyId, m.BranchId);

        return db.TryExecuteInboxAsync(
            context.MessageId,
            nameof(ApprovalCompletedConsumer),
            async ct =>
            {
                if (m.DocumentType is ApprovalDocumentType.SalesQuote or ApprovalDocumentType.PurchaseQuote)
                {
                    var quote = await db.Quotes
                        .FirstOrDefaultAsync(q => q.Id == m.DocumentId, ct);

                    if (quote is null)
                    {
                        return;
                    }

                    if (m.IsApproved)
                    {
                        quote.MarkApproved(m.DecidedByUserId, m.CompletedAtUtc);
                    }
                    else
                    {
                        quote.MarkRejected(m.Reason, m.CompletedAtUtc);
                    }

                    await db.SaveChangesAsync(ct);
                    return;
                }

                var order = await db.Orders
                    .Include(o => o.Lines)
                    .FirstOrDefaultAsync(o => o.Id == m.DocumentId, ct);

                if (order is null)
                {
                    return;
                }

                if (m.IsApproved)
                {
                    order.MarkApproved(m.DecidedByUserId, m.CompletedAtUtc);

                    if (m.DocumentType == ApprovalDocumentType.SalesOrder
                        && order.ReserveStockOnApproval
                        && order.WarehouseId.HasValue
                        && !order.IsStockReserved
                        && stockReservations is not null)
                    {
                        var items = order.Lines
                            .Where(l => l.ProductId.HasValue && l.Quantity > 0)
                            .Select(l => new StockReservationLineInput(l.ProductId!.Value, l.Quantity))
                            .ToList();

                        if (items.Count > 0)
                        {
                            await stockReservations.ReserveForReferenceAsync(
                                "SalesOrder",
                                order.Id,
                                order.DocumentNumber,
                                order.WarehouseId.Value,
                                items,
                                ct: ct);
                            order.MarkStockReserved(m.CompletedAtUtc);
                        }
                    }
                }
                else
                {
                    order.MarkRejected(m.Reason, m.CompletedAtUtc);
                }

                await db.SaveChangesAsync(ct);
            },
            context.CancellationToken);
    }

    private void Enter(Guid tenantId, Guid companyId, Guid branchId)
    {
        tenant.SetTenant(tenantId);
        tenant.SetCompany(companyId);
        if (branchId != Guid.Empty)
        {
            tenant.SetBranch(branchId);
        }
        else
        {
            tenant.SetAllBranchesScope();
        }
    }
}
