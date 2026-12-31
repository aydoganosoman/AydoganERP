using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Common;

internal static class OrderConversionHelpers
{
    public const int MaxOrdersPerConversion = 50;

    public sealed record SelectedOrderLine(Order Order, OrderLine Line, decimal Quantity);

    public static async Task<List<Order>> LoadAndValidateOrdersAsync(
        IOrdersDbContext db,
        IReadOnlyList<Guid> orderIds,
        CancellationToken ct)
    {
        var distinctIds = orderIds.Where(id => id != Guid.Empty).Distinct().ToList();
        Guard.Against(distinctIds.Count == 0, "En az bir sipariş seçilmelidir.");
        Guard.Against(
            distinctIds.Count > MaxOrdersPerConversion,
            $"Tek seferde en fazla {MaxOrdersPerConversion} sipariş dönüştürülebilir.");

        var orders = await db.Orders
            .Include(o => o.Lines)
            .Where(o => distinctIds.Contains(o.Id))
            .OrderBy(o => o.OrderDate)
            .ThenBy(o => o.DocumentNumber)
            .ToListAsync(ct);

        if (orders.Count != distinctIds.Count)
        {
            var found = orders.Select(o => o.Id).ToHashSet();
            var missing = distinctIds.First(id => !found.Contains(id));
            throw new NotFoundException(nameof(Order), missing);
        }

        foreach (var order in orders)
        {
            order.EnsureConvertible();
        }

        var first = orders[0];
        if (orders.Any(o => o.Direction != first.Direction))
        {
            throw new DomainException("Birleştirilecek siparişlerin tamamı aynı yönde (satış veya alış) olmalıdır.");
        }

        if (orders.Any(o => !string.Equals(o.Currency, first.Currency, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException("Birleştirilecek siparişlerin tamamı aynı para biriminde olmalıdır.");
        }

        EnsureSameCustomer(orders);

        return orders;
    }

    public static List<SelectedOrderLine> SelectLines(
        IReadOnlyList<Order> orders,
        IReadOnlyList<OrderLineConversionQuantity>? requestedQuantities,
        Func<OrderLine, decimal> remainingSelector,
        string documentLabel)
    {
        var selected = new List<SelectedOrderLine>();

        if (requestedQuantities is { Count: > 0 })
        {
            var lineMap = orders
                .SelectMany(o => o.Lines.Select(l => (Order: o, Line: l)))
                .ToDictionary(x => x.Line.Id);

            var aggregated = requestedQuantities
                .GroupBy(q => q.OrderLineId)
                .Select(g => new OrderLineConversionQuantity(
                    g.Key,
                    Math.Round(g.Sum(x => x.Quantity), 4, MidpointRounding.AwayFromZero)))
                .ToList();

            foreach (var item in aggregated)
            {
                Guard.Against(item.Quantity <= 0, "Dönüştürülecek satır miktarı sıfırdan büyük olmalıdır.");
                if (!lineMap.TryGetValue(item.OrderLineId, out var pair))
                {
                    throw new DomainException($"Seçilen siparişlerde {item.OrderLineId} numaralı satır bulunamadı.");
                }

                var remaining = remainingSelector(pair.Line);
                Guard.Against(
                    item.Quantity > remaining,
                    $"{pair.Order.DocumentNumber} siparişindeki '{pair.Line.Description}' satırı için en fazla {remaining} {documentLabel} oluşturulabilir.");

                selected.Add(new SelectedOrderLine(pair.Order, pair.Line, item.Quantity));
            }
        }
        else
        {
            foreach (var order in orders)
            {
                foreach (var line in order.Lines.OrderBy(l => l.LineNumber))
                {
                    var remaining = remainingSelector(line);
                    if (remaining > 0)
                    {
                        selected.Add(new SelectedOrderLine(order, line, remaining));
                    }
                }
            }
        }

        Guard.Against(selected.Count == 0, $"Dönüştürülecek kalan {documentLabel} satırı bulunamadı.");
        return selected;
    }

    public static OrderConversionParty BuildParty(Order first) =>
        new(
            Name: first.ProspectName ?? $"Cari {first.CustomerId}",
            TaxNumber: first.ProspectTaxNumber,
            Address: first.ProspectAddress ?? first.ShippingAddress,
            Email: first.ProspectEmail,
            Phone: first.ProspectPhone);

    public static IReadOnlyList<OrderConversionLine> BuildConversionLines(
        IReadOnlyList<SelectedOrderLine> selected) =>
        selected.Select(s => new OrderConversionLine(
            ProductId: s.Line.ProductId,
            ProductCode: s.Line.ProductCode,
            Description: s.Line.Description,
            UnitCode: s.Line.UnitCode,
            Quantity: s.Quantity,
            UnitPrice: s.Line.UnitPrice,
            DiscountRate: s.Line.DiscountRate,
            VatRate: s.Line.VatRate,
            WarehouseId: s.Order.WarehouseId)).ToList();

    private static void EnsureSameCustomer(IReadOnlyList<Order> orders)
    {
        var first = orders[0];
        if (orders.Any(o => o.CustomerId.HasValue))
        {
            if (orders.Any(o => o.CustomerId != first.CustomerId))
            {
                throw new DomainException("Birleştirilecek siparişlerin tamamı aynı cariye ait olmalıdır.");
            }

            return;
        }

        var firstTax = Normalize(first.ProspectTaxNumber);
        if (orders.Any(o => Normalize(o.ProspectTaxNumber) is not null))
        {
            if (orders.Any(o => !string.Equals(Normalize(o.ProspectTaxNumber), firstTax, StringComparison.OrdinalIgnoreCase)))
            {
                throw new DomainException("Birleştirilecek siparişlerin tamamı aynı müşteriye (vergi numarası) ait olmalıdır.");
            }

            return;
        }

        var firstName = Normalize(first.ProspectName);
        if (orders.Any(o => !string.Equals(Normalize(o.ProspectName), firstName, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException("Birleştirilecek siparişlerin tamamı aynı müşteriye ait olmalıdır.");
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
