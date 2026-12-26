using Finance.Domain.Enums;

namespace Finance.Application.Features.CommercialReceipts.Common;

public sealed record CommercialReceiptListFilter(
    CommercialReceiptType? ReceiptType = null,
    CommercialReceiptChannel? Channel = null,
    CommercialReceiptStatus? Status = null,
    InvoicePaymentStatus? PaymentStatus = null,
    bool? Converted = null,
    Guid? CustomerId = null,
    Guid? WarehouseId = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Currency = null,
    string? Q = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null);
