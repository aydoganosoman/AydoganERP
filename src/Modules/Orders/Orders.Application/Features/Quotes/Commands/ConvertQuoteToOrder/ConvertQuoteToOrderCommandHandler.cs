using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Orders.Application.Abstractions;
using Orders.Application.Features.Orders.Dtos;
using Orders.Domain.Entities;
using Orders.Domain.Enums;

namespace Orders.Application.Features.Quotes.Commands.ConvertQuoteToOrder;

public sealed class ConvertQuoteToOrderCommandHandler(IOrdersDbContext db)
    : ICommandHandler<ConvertQuoteToOrderCommand, OrderDetailDto>
{
    public async Task<OrderDetailDto> Handle(ConvertQuoteToOrderCommand request, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes
            .Include(q => q.Lines)
            .FirstOrDefaultAsync(q => q.Id == request.QuoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(Quote), request.QuoteId);

        Guard.Against(
            quote.Status is not (QuoteStatus.Approved or QuoteStatus.CustomerAccepted),
            "Yalnızca onaylanmış teklifler siparişe dönüştürülebilir.");

        var nowUtc = DateTime.UtcNow;
        var orderDate = request.OrderDate ?? nowUtc;
        var orderNumber = string.IsNullOrWhiteSpace(request.OrderDocumentNumber)
            ? BuildOrderNumber(quote.DocumentNumber, orderDate)
            : request.OrderDocumentNumber.Trim();

        var lineSpecs = quote.Lines
            .OrderBy(l => l.LineNumber)
            .Select(l => new OrderLineSpec(
                l.ProductId,
                l.ProductCode,
                l.Description,
                l.UnitCode,
                l.Quantity,
                l.UnitPrice,
                l.DiscountRate,
                l.VatRate));

        var order = Order.Create(
            Guid.NewGuid(),
            quote.TenantId,
            quote.CompanyId,
            quote.BranchId,
            orderNumber,
            quote.Direction,
            orderDate,
            request.ExpectedDeliveryDate,
            quote.Id,
            quote.CustomerId,
            quote.ProspectName,
            quote.ProspectTaxNumber,
            quote.ProspectPhone,
            quote.ProspectEmail,
            quote.ProspectAddress,
            quote.Currency,
            quote.ExchangeRate,
            request.WarehouseId,
            request.ReserveStockOnApproval,
            OrderSourceChannel.QuoteConversion,
            externalOrderId: null,
            externalOrderNumber: null,
            integrationConnectionId: null,
            cargoCompany: null,
            cargoTrackingNumber: null,
            shippingAddress: quote.ProspectAddress,
            notes: quote.Notes,
            lines: lineSpecs,
            nowUtc: nowUtc);

        quote.MarkConverted(order.Id, nowUtc);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return OrderMapping.ToDetailDto(order, []);
    }

    private static string BuildOrderNumber(string quoteNumber, DateTime orderDate)
    {
        var candidate = $"SIP-{orderDate:yyyyMMdd}-{quoteNumber}";
        return candidate.Length <= Order.DocumentNumberMaxLength
            ? candidate
            : candidate[..Order.DocumentNumberMaxLength];
    }
}
