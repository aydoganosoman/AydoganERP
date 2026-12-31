using Orders.Domain.Entities;

namespace Orders.Application.Features.Quotes.Dtos;

internal static class QuoteMapping
{
    public static QuoteDto ToDto(Quote q) =>
        new(
            q.Id,
            q.BranchId,
            q.DocumentNumber,
            q.Direction,
            q.Status,
            q.RevisionNo,
            q.QuoteDate,
            q.ValidUntil,
            q.CustomerId,
            q.ProspectName,
            q.Currency,
            q.ExchangeRate,
            q.SubTotal,
            q.DiscountTotal,
            q.VatTotal,
            q.GrandTotal,
            q.ApprovalRequestId,
            q.ConvertedOrderId,
            q.CreatedAtUtc,
            q.UpdatedAtUtc);

    public static QuoteDetailDto ToDetailDto(Quote q) =>
        new(
            q.Id,
            q.BranchId,
            q.DocumentNumber,
            q.Direction,
            q.Status,
            q.RevisionNo,
            q.QuoteDate,
            q.ValidUntil,
            q.CustomerId,
            q.ProspectName,
            q.ProspectTaxNumber,
            q.ProspectPhone,
            q.ProspectEmail,
            q.ProspectAddress,
            q.Currency,
            q.ExchangeRate,
            q.Notes,
            q.SubTotal,
            q.DiscountTotal,
            q.VatTotal,
            q.GrandTotal,
            q.ApprovalRequestId,
            q.ApprovedAtUtc,
            q.ApprovedByUserId,
            q.RejectionReason,
            q.ConvertedOrderId,
            q.CreatedAtUtc,
            q.UpdatedAtUtc,
            q.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new QuoteLineDto(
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
                    l.LineTotal))
                .ToList());

    public static IEnumerable<OrderLineSpec> ToSpecs(IEnumerable<QuoteLineInput> lines) =>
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
