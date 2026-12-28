using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Domain.Enums;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;

public sealed class GetCustomerProfitabilityReportQueryHandler(
    IFinanceDbContext db,
    IProductCostReader? productCostReader = null)
    : IQueryHandler<GetCustomerProfitabilityReportQuery, IReadOnlyList<CustomerProfitabilityItemDto>>
{
    private const string SourceInvoice = "Invoice";
    private const string SourceCommercialReceipt = "CommercialReceipt";

    public async Task<IReadOnlyList<CustomerProfitabilityItemDto>> Handle(
        GetCustomerProfitabilityReportQuery request,
        CancellationToken cancellationToken)
    {
        var fromUtc = request.From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toExclusiveUtc = request.To?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var currency = string.IsNullOrWhiteSpace(request.Currency) ? null : request.Currency.Trim().ToUpperInvariant();
        var groupByProduct = string.Equals(request.GroupBy?.Trim(), "product", StringComparison.OrdinalIgnoreCase);

        var invQuery = db.Invoices
            .AsNoTracking()
            .Where(i => i.CustomerId == request.CustomerId
                && i.Status == InvoiceStatus.Issued
                && ((i.InvoiceType == InvoiceType.Outgoing && i.Kind != InvoiceKind.Return)
                    || (i.InvoiceType == InvoiceType.Incoming && i.Kind == InvoiceKind.Return)));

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
                && (r.ReceiptType == CommercialReceiptType.Sales || r.ReceiptType == CommercialReceiptType.SalesReturn));

        if (fromUtc.HasValue) recQuery = recQuery.Where(r => r.ReceiptDate >= fromUtc.Value);
        if (toExclusiveUtc.HasValue) recQuery = recQuery.Where(r => r.ReceiptDate < toExclusiveUtc.Value);
        if (currency is not null) recQuery = recQuery.Where(r => r.Currency == currency);

        var receipts = await recQuery
            .Include(r => r.Lines)
            .ToListAsync(cancellationToken);

        var lines = new List<ProfitLine>();
        var documents = new List<(string SourceType, Guid SourceId)>();
        var productIds = new HashSet<Guid>();

        foreach (var inv in invoices)
        {
            var isReturn = inv.Kind == InvoiceKind.Return;
            var addedDoc = false;
            foreach (var l in inv.Lines)
            {
                var wh = l.WarehouseId ?? inv.WarehouseId;
                if (request.WarehouseId.HasValue && wh != request.WarehouseId.Value) continue;
                if (!addedDoc) { documents.Add((SourceInvoice, inv.Id)); addedDoc = true; }
                if (l.ProductId.HasValue) productIds.Add(l.ProductId.Value);
                lines.Add(new ProfitLine(SourceInvoice, inv.Id, l.ProductId, l.ProductCode, l.Description,
                    l.Quantity, l.NetAmount, isReturn, inv.Currency, inv.ExchangeRate));
            }
        }

        foreach (var rec in receipts)
        {
            var isReturn = rec.ReceiptType == CommercialReceiptType.SalesReturn;
            var addedDoc = false;
            foreach (var l in rec.Lines)
            {
                var wh = l.WarehouseId ?? rec.WarehouseId;
                if (request.WarehouseId.HasValue && wh != request.WarehouseId.Value) continue;
                if (!addedDoc) { documents.Add((SourceCommercialReceipt, rec.Id)); addedDoc = true; }
                if (l.ProductId.HasValue) productIds.Add(l.ProductId.Value);
                lines.Add(new ProfitLine(SourceCommercialReceipt, rec.Id, l.ProductId, l.ProductCode, l.Description,
                    l.Quantity, l.NetAmount, isReturn, rec.Currency, rec.ExchangeRate));
            }
        }

        ProductCostLookupResult? costs = null;
        if (productCostReader is not null && productIds.Count > 0)
        {
            costs = await productCostReader.GetUnitCostsAsync(documents, productIds, cancellationToken);
        }

        decimal ResolveLineCogs(ProfitLine l)
        {
            if (costs is null || !l.ProductId.HasValue)
            {
                return 0m;
            }

            var key = new ProductDocumentCostKey(l.SourceType, l.DocumentId, l.ProductId.Value);
            var tryUnitCost = costs.MovementUnitCosts.TryGetValue(key, out var movCost)
                ? movCost
                : costs.ProductPurchasePrices.GetValueOrDefault(l.ProductId.Value, 0m);

            if (tryUnitCost <= 0m)
            {
                return 0m;
            }

            var unitCostInDocCurrency = !CurrencyCodes.IsLocal(l.Currency) && l.ExchangeRate > 0m
                ? tryUnitCost / l.ExchangeRate
                : tryUnitCost;

            return unitCostInDocCurrency * l.Quantity;
        }

        var items = lines
            .GroupBy(l => groupByProduct
                ? new GroupKey(l.ProductId, l.Sku ?? string.Empty, l.ProductName, l.Currency)
                : new GroupKey(null, string.Empty, string.Empty, l.Currency))
            .Select(g =>
            {
                var grossSales = Round2(g.Where(x => !x.IsReturn).Sum(x => x.NetAmount));
                var salesReturns = Round2(g.Where(x => x.IsReturn).Sum(x => x.NetAmount));
                var netSales = Round2(grossSales - salesReturns);
                var cogs = Round2(g.Sum(x => x.IsReturn ? -ResolveLineCogs(x) : ResolveLineCogs(x)));
                var grossProfit = Round2(netSales - cogs);
                var margin = netSales > 0m ? Round2(grossProfit / netSales * 100m) : 0m;

                return new CustomerProfitabilityItemDto(
                    groupByProduct ? g.Key.ProductId : null,
                    groupByProduct && !string.IsNullOrWhiteSpace(g.Key.Sku) ? g.Key.Sku : null,
                    groupByProduct ? g.Key.ProductName : null,
                    grossSales,
                    salesReturns,
                    netSales,
                    cogs,
                    grossProfit,
                    margin,
                    g.Key.Currency);
            });

        var sorted = (request.SortBy?.Trim().ToLowerInvariant(), request.SortDesc) switch
        {
            ("grossprofit", false) => items.OrderBy(x => x.GrossProfit).ThenBy(x => x.Currency),
            ("grossprofit", true) => items.OrderByDescending(x => x.GrossProfit).ThenBy(x => x.Currency),
            ("grossmarginpercent", false) => items.OrderBy(x => x.GrossMarginPercent).ThenBy(x => x.Currency),
            ("grossmarginpercent", true) => items.OrderByDescending(x => x.GrossMarginPercent).ThenBy(x => x.Currency),
            ("netsales", false) => items.OrderBy(x => x.NetSales).ThenBy(x => x.Currency),
            _ => items.OrderByDescending(x => x.NetSales).ThenBy(x => x.Currency)
        };

        return sorted.ToList();
    }

    private static decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    private sealed record ProfitLine(
        string SourceType,
        Guid DocumentId,
        Guid? ProductId,
        string? Sku,
        string ProductName,
        decimal Quantity,
        decimal NetAmount,
        bool IsReturn,
        string Currency,
        decimal ExchangeRate);

    private sealed record GroupKey(Guid? ProductId, string Sku, string ProductName, string Currency);
}
