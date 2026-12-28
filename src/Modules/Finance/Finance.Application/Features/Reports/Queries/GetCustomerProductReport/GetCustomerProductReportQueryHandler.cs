using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProductReport;

public sealed class GetCustomerProductReportQueryHandler(IFinanceDbContext db)
    : IQueryHandler<GetCustomerProductReportQuery, PagedResult<CustomerProductReportItemDto>>
{
    public async Task<PagedResult<CustomerProductReportItemDto>> Handle(
        GetCustomerProductReportQuery request,
        CancellationToken cancellationToken)
    {
        var (invoiceType, isReturn, receiptType) = request.ReportType switch
        {
            CustomerProductReportType.Purchased => (InvoiceType.Incoming, false, CommercialReceiptType.Purchase),
            CustomerProductReportType.PurchaseReturn => (InvoiceType.Outgoing, true, CommercialReceiptType.PurchaseReturn),
            CustomerProductReportType.SalesReturn => (InvoiceType.Incoming, true, CommercialReceiptType.SalesReturn),
            _ => (InvoiceType.Outgoing, false, CommercialReceiptType.Sales)
        };

        var fromUtc = request.From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = request.To?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? null : request.Currency.Trim().ToUpperInvariant();

        var invQuery = db.Invoices
            .AsNoTracking()
            .Where(i => i.CustomerId == request.CustomerId
                && i.Status == InvoiceStatus.Issued
                && i.InvoiceType == invoiceType
                && (isReturn ? i.Kind == InvoiceKind.Return : i.Kind != InvoiceKind.Return));

        if (fromUtc.HasValue) invQuery = invQuery.Where(i => i.InvoiceDate >= fromUtc.Value);
        if (toExclusiveUtc.HasValue) invQuery = invQuery.Where(i => i.InvoiceDate < toExclusiveUtc.Value);
        if (currency is not null) invQuery = invQuery.Where(i => i.Currency == currency);

        var invoices = await invQuery
            .Include(i => i.Lines)
            .ToListAsync(cancellationToken);

        var recQuery = db.CommercialReceipts
            .AsNoTracking()
            .Where(r => r.CustomerId == request.CustomerId
                && r.Status == CommercialReceiptStatus.Posted
                && r.ConvertedInvoiceId == null
                && r.ReceiptType == receiptType);

        if (fromUtc.HasValue) recQuery = recQuery.Where(r => r.ReceiptDate >= fromUtc.Value);
        if (toExclusiveUtc.HasValue) recQuery = recQuery.Where(r => r.ReceiptDate < toExclusiveUtc.Value);
        if (currency is not null) recQuery = recQuery.Where(r => r.Currency == currency);

        var receipts = await recQuery
            .Include(r => r.Lines)
            .ToListAsync(cancellationToken);

        var lines = new List<FlatLine>();
        foreach (var inv in invoices)
        {
            foreach (var l in inv.Lines)
            {
                var lineWarehouseId = l.WarehouseId ?? inv.WarehouseId;
                if (request.WarehouseId.HasValue && lineWarehouseId != request.WarehouseId.Value)
                {
                    continue;
                }

                lines.Add(new FlatLine(
                    inv.Id, l.ProductId, l.ProductCode, l.Description, l.UnitCode,
                    l.Quantity, l.NetAmount, l.VatAmount, l.LineTotal, inv.Currency));
            }
        }

        foreach (var rec in receipts)
        {
            foreach (var l in rec.Lines)
            {
                var lineWarehouseId = l.WarehouseId ?? rec.WarehouseId;
                if (request.WarehouseId.HasValue && lineWarehouseId != request.WarehouseId.Value)
                {
                    continue;
                }

                lines.Add(new FlatLine(
                    rec.Id, l.ProductId, l.ProductCode, l.Description, l.UnitCode,
                    l.Quantity, l.NetAmount, l.VatAmount, l.LineTotal, rec.Currency));
            }
        }

        var grouped = lines
            .GroupBy(l => new
            {
                l.ProductId,
                Sku = l.Sku ?? string.Empty,
                Name = l.ProductName,
                l.UnitCode,
                l.Currency
            })
            .Select(g =>
            {
                var totalQty = Math.Round(g.Sum(x => x.Quantity), 4, MidpointRounding.AwayFromZero);
                var netTotal = Math.Round(g.Sum(x => x.NetAmount), 2, MidpointRounding.AwayFromZero);
                var vatTotal = Math.Round(g.Sum(x => x.VatAmount), 2, MidpointRounding.AwayFromZero);
                var grandTotal = Math.Round(g.Sum(x => x.LineTotal), 2, MidpointRounding.AwayFromZero);
                var avgPrice = totalQty > 0m ? Math.Round(netTotal / totalQty, 2, MidpointRounding.AwayFromZero) : 0m;
                return new CustomerProductReportItemDto(
                    g.Key.ProductId,
                    string.IsNullOrWhiteSpace(g.Key.Sku) ? null : g.Key.Sku,
                    g.Key.Name,
                    g.Key.UnitCode,
                    totalQty,
                    avgPrice,
                    netTotal,
                    vatTotal,
                    grandTotal,
                    g.Key.Currency,
                    g.Select(x => x.DocumentId).Distinct().Count());
            });

        var sorted = (request.SortBy?.Trim().ToLowerInvariant(), request.SortDesc) switch
        {
            ("totalquantity", false) => grouped.OrderBy(x => x.TotalQuantity).ThenBy(x => x.ProductName),
            ("totalquantity", true) => grouped.OrderByDescending(x => x.TotalQuantity).ThenBy(x => x.ProductName),
            ("productname", false) => grouped.OrderBy(x => x.ProductName),
            ("productname", true) => grouped.OrderByDescending(x => x.ProductName),
            ("grandtotal", false) => grouped.OrderBy(x => x.GrandTotal).ThenBy(x => x.ProductName),
            _ => grouped.OrderByDescending(x => x.GrandTotal).ThenBy(x => x.ProductName)
        };

        var allItems = sorted.ToList();
        var paged = allItems
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new PagedResult<CustomerProductReportItemDto>(paged, request.Page, request.PageSize, allItems.Count);
    }

    private sealed record FlatLine(
        Guid DocumentId,
        Guid? ProductId,
        string? Sku,
        string ProductName,
        string UnitCode,
        decimal Quantity,
        decimal NetAmount,
        decimal VatAmount,
        decimal LineTotal,
        string Currency);
}
