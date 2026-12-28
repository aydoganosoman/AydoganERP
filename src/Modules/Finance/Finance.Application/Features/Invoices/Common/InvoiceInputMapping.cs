using Finance.Domain.Entities;

namespace Finance.Application.Features.Invoices.Common;

internal static class InvoiceInputMapping
{
    public static InvoiceHeader ToHeader(this IInvoiceInput input) =>
        new(input.InvoiceDate, input.CustomerId, (input.Party ?? new InvoicePartyInput()).ToDomain(),
            input.DocumentType, input.Scenario, input.Kind, input.Currency, input.ExchangeRate,
            input.DueDate, input.Notes, input.ReturnInvoiceNumber, input.ReturnInvoiceDate,
            input.PaymentIban, input.InvoiceDiscountRate, input.InvoiceDiscountAmount, input.RoundingAmount,
            input.IssueTime, input.ReplacesDespatch, input.DocumentSeriesId, input.PaymentMeansCode,
            input.PaymentDueDate, input.PaymentNote, input.DespatchReferences?.Select(r => r.ToDomain()).ToList(),
            input.OrderNumber, input.OrderDate, input.IncotermsCode, input.TransportModeCode, input.WarehouseId,
            input.DocumentNumber);

    public static IEnumerable<InvoiceLineData> ToLines(this IInvoiceInput input) =>
        (input.Lines ?? []).Select(l => l.ToDomain());
}
