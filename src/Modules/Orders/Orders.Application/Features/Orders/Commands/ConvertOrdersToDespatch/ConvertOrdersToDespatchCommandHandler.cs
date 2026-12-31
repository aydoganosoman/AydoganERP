using BuildingBlocks.Application.Messaging;
using Finance.Contracts;
using Inventory.Contracts;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Common;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;

public sealed class ConvertOrdersToDespatchCommandHandler(
    IOrdersDbContext db,
    IOrderDocumentConverter converter,
    IStockReservationService? stockReservations = null)
    : ICommandHandler<ConvertOrdersToDespatchCommand, ConvertOrdersToDespatchResult>
{
    public async Task<ConvertOrdersToDespatchResult> Handle(
        ConvertOrdersToDespatchCommand request,
        CancellationToken cancellationToken)
    {
        var orders = await OrderConversionHelpers.LoadAndValidateOrdersAsync(db, request.OrderIds, cancellationToken);
        var selected = OrderConversionHelpers.SelectLines(
            orders,
            request.LineQuantities,
            line => line.RemainingDespatchQuantity,
            "irsaliye");

        var first = orders[0];
        var despatchDate = request.DespatchDate ?? DateTime.UtcNow;
        var warehouseId = orders.Select(o => o.WarehouseId).FirstOrDefault(w => w.HasValue);

        var created = await converter.CreateDraftDespatchFromOrdersAsync(
            new CreateDespatchFromOrdersInput(
                IsPurchase: first.Direction == OrderDirection.Purchase,
                DespatchDate: despatchDate,
                CustomerId: first.CustomerId,
                Party: OrderConversionHelpers.BuildParty(first),
                WarehouseId: warehouseId,
                Notes: request.Notes,
                Lines: OrderConversionHelpers.BuildConversionLines(selected)),
            cancellationToken);

        var nowUtc = DateTime.UtcNow;
        foreach (var item in selected)
        {
            item.Order.RecordDespatch(item.Line.Id, item.Quantity, nowUtc);

            db.OrderDocumentLinks.Add(OrderDocumentLink.Create(
                Guid.NewGuid(),
                item.Order.TenantId,
                item.Order.CompanyId,
                item.Order.BranchId,
                item.Order.Id,
                item.Order.DocumentNumber,
                item.Order.OrderDate,
                item.Line.Id,
                OrderTargetDocumentType.Despatch,
                created.Id,
                created.DocumentNumber,
                item.Quantity,
                nowUtc));
        }

        var affectedOrders = selected
            .GroupBy(s => s.Order.Id)
            .Select(g => (Order: g.First().Order, Items: g.ToList()))
            .ToList();

        if (stockReservations is not null)
        {
            foreach (var (order, items) in affectedOrders)
            {
                if (!order.IsStockReserved || order.Direction != OrderDirection.Sales)
                {
                    continue;
                }

                var stockItems = items
                    .Where(i => i.Line.ProductId.HasValue && i.Quantity > 0)
                    .Select(i => new StockReservationLineInput(i.Line.ProductId!.Value, i.Quantity))
                    .ToList();

                if (stockItems.Count > 0)
                {
                    await stockReservations.ConsumeForReferenceAsync("SalesOrder", order.Id, stockItems, cancellationToken);
                }

                if (order.Status == OrderStatus.Completed)
                {
                    order.MarkStockReservationReleased(nowUtc);
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        return new ConvertOrdersToDespatchResult(created.Id, created.DocumentNumber, affectedOrders.Count);
    }
}
