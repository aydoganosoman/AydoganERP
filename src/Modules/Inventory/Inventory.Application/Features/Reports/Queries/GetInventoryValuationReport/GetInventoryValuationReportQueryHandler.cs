using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Reports.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.Reports.Queries.GetInventoryValuationReport;

public class GetInventoryValuationReportQueryHandler(IInventoryDbContext db, IExchangeRateProvider? exchangeRates = null)
    : IQueryHandler<GetInventoryValuationReportQuery, InventoryValuationReportDto>
{
    public async Task<InventoryValuationReportDto> Handle(
        GetInventoryValuationReportQuery request,
        CancellationToken cancellationToken)
    {
        var query =
            from stock in db.WarehouseStocks.AsNoTracking()
            join warehouse in db.Warehouses.AsNoTracking() on stock.WarehouseId equals warehouse.Id
            join product in db.Products.AsNoTracking() on stock.ProductId equals product.Id
            where product.ProductType == ProductType.Goods
            select new { stock, warehouse, product };

        if (request.WarehouseId.HasValue)
            query = query.Where(x => x.stock.WarehouseId == request.WarehouseId.Value);

        if (request.CategoryId.HasValue)
            query = query.Where(x => x.product.CategoryId == request.CategoryId.Value);

        if (request.NonZeroOnly)
            query = query.Where(x => x.stock.OnHandQuantity != 0 || x.stock.InTransitInQuantity != 0);

        var rows = await query
            .OrderBy(x => x.warehouse.Code)
            .ThenBy(x => x.product.Sku)
            .Select(x => new
            {
                x.warehouse.Id,
                x.warehouse.Code,
                WarehouseName = x.warehouse.Name,
                x.product.ProductType,
                ProductId = x.product.Id,
                x.product.Sku,
                ProductName = x.product.Name,
                x.product.UnitCode,
                x.product.PurchasePrice,
                x.product.Currency,
                x.stock.OnHandQuantity,
                x.stock.ReservedQuantity,
                x.stock.InTransitInQuantity,
                x.stock.AverageUnitCost
            })
            .ToListAsync(cancellationToken);

        // Cache FX rates for fallback valuation when a stock row has no TRY average cost yet.
        var fxRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        if (exchangeRates is not null)
        {
            var foreignCurrencies = rows
                .Where(r => r.AverageUnitCost <= 0 && r.PurchasePrice > 0 && !CurrencyCodes.IsLocal(r.Currency))
                .Select(r => CurrencyCodes.Normalize(r.Currency))
                .Distinct()
                .ToList();

            foreach (var code in foreignCurrencies)
            {
                var rate = await exchangeRates.GetRateAsync(code, cancellationToken: cancellationToken);
                if (rate?.PerUnitForexSelling is > 0)
                {
                    fxRates[code] = rate.PerUnitForexSelling.Value;
                }
            }
        }

        var items = rows.Select(r =>
        {
            var unitCost = r.AverageUnitCost;
            if (unitCost <= 0 && r.PurchasePrice > 0)
            {
                if (CurrencyCodes.IsLocal(r.Currency))
                {
                    unitCost = r.PurchasePrice;
                }
                else if (fxRates.TryGetValue(CurrencyCodes.Normalize(r.Currency), out var rate))
                {
                    unitCost = Math.Round(r.PurchasePrice * rate, 6, MidpointRounding.AwayFromZero);
                }
            }

            var totalValue = Math.Round(r.OnHandQuantity * unitCost, 2, MidpointRounding.AwayFromZero);
            return new InventoryValuationItemDto(
                r.Id,
                r.Code,
                r.WarehouseName,
                r.ProductId,
                r.Sku,
                r.ProductName,
                r.UnitCode,
                r.OnHandQuantity,
                r.ReservedQuantity,
                r.OnHandQuantity - r.ReservedQuantity,
                r.InTransitInQuantity,
                unitCost,
                totalValue);
        }).ToList();

        var summaries = items
            .GroupBy(i => new { i.WarehouseId, i.WarehouseCode, i.WarehouseName })
            .OrderBy(g => g.Key.WarehouseCode)
            .Select(g => new WarehouseValuationSummaryDto(
                g.Key.WarehouseId,
                g.Key.WarehouseCode,
                g.Key.WarehouseName,
                g.Count(),
                g.Sum(x => x.OnHandQuantity),
                g.Sum(x => x.TotalValue)))
            .ToList();

        return new InventoryValuationReportDto(
            DateTime.UtcNow,
            CurrencyCodes.Default,
            summaries.Sum(s => s.TotalValue),
            summaries,
            items);
    }
}
