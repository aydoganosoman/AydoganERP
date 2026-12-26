namespace Finance.Application.Features.CommercialReceipts.Dtos;

public sealed record ConvertReceiptsToInvoiceResult(Guid InvoiceId, int ConvertedReceiptCount);
