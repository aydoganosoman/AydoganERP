using Orders.Domain.Entities;

namespace Orders.Application.Features.Orders.Dtos;

internal static class OrderMapping
{
    public static OrderDto ToDto(Order o) =>
        new(
            o.Id,
            o.BranchId,
            o.DocumentNumber,
            o.Direction,
            o.Status,
            o.OrderDate,
            o.ExpectedDeliveryDate,
            o.SourceQuoteId,
            o.CustomerId,
            o.ProspectName,
            o.Currency,
            o.ExchangeRate,
            o.WarehouseId,
            o.ReserveStockOnApproval,
            o.IsStockReserved,
            o.SourceChannel,
            o.ExternalOrderId,
            o.ExternalOrderNumber,
            o.SubTotal,
            o.DiscountTotal,
            o.VatTotal,
            o.GrandTotal,
            o.ApprovalRequestId,
            o.CreatedAtUtc,
            o.UpdatedAtUtc);

    public static OrderDetailDto ToDetailDto(Order o, IReadOnlyList<OrderDocumentLinkDto> linkedDocuments) =>
        new(
            o.Id,
            o.BranchId,
            o.DocumentNumber,
            o.Direction,
            o.Status,
            o.OrderDate,
            o.ExpectedDeliveryDate,
            o.SourceQuoteId,
            o.CustomerId,
            o.ProspectName,
            o.ProspectTaxNumber,
            o.ProspectPhone,
            o.ProspectEmail,
            o.ProspectAddress,
            o.Currency,
            o.ExchangeRate,
            o.WarehouseId,
            o.ReserveStockOnApproval,
            o.IsStockReserved,
            o.SourceChannel,
            o.ExternalOrderId,
            o.ExternalOrderNumber,
            o.IntegrationConnectionId,
            o.CargoCompany,
            o.CargoTrackingNumber,
            o.ShippingAddress,
            o.Notes,
            o.SubTotal,
            o.DiscountTotal,
            o.VatTotal,
            o.GrandTotal,
            o.ApprovalRequestId,
            o.ApprovedAtUtc,
            o.ApprovedByUserId,
            o.RejectionReason,
            o.CreatedAtUtc,
            o.UpdatedAtUtc,
            o.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new OrderLineDto(
                    l.Id,
                    l.LineNumber,
                    l.ProductId,
                    l.ProductCode,
                    l.Description,
                    l.UnitCode,
                    l.Quantity,
                    l.UnitPrice,
                    l.DiscountRate,
                    l.VatRate,
                    l.LineSubTotal,
                    l.LineDiscountAmount,
                    l.LineVatAmount,
                    l.LineTotal,
                    l.DespatchedQuantity,
                    l.InvoicedQuantity,
                    l.RemainingDespatchQuantity,
                    l.RemainingInvoiceQuantity))
                .ToList(),
            linkedDocuments);

    public static IEnumerable<OrderLineSpec> ToSpecs(IEnumerable<OrderLineInput> lines) =>
        lines.Select(l => new OrderLineSpec(
            l.ProductId,
            l.ProductCode,
            l.Description,
            l.UnitCode,
            l.Quantity,
            l.UnitPrice,
            l.DiscountRate,
            l.VatRate));
}
