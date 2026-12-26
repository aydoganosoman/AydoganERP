using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;

namespace Finance.Application.Features.CommercialReceipts.Commands.AddReceiptPayment;

public sealed record AddReceiptPaymentCommand(
    Guid Id,
    IReadOnlyList<CommercialReceiptPaymentInput> Payments)
    : ICommand<CommercialReceiptDto>, IFinanceRequest;
