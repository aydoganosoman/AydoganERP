using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;

namespace Finance.Application.Features.CommercialReceipts.Commands.PostCommercialReceipt;

public sealed record PostCommercialReceiptCommand(
    Guid Id,
    IReadOnlyList<CommercialReceiptPaymentInput>? Payments = null,
    string? ReceiptNumber = null)
    : ICommand<CommercialReceiptDto>, IFinanceRequest;
