namespace Orders.Application.Features.Orders.Commands.ConvertOrdersToInvoice;

public sealed record ConvertOrdersToInvoiceResult(Guid InvoiceId, string? DocumentNumber, int LinkedOrderCount);
