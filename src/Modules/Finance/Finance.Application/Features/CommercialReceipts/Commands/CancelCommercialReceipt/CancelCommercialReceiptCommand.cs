using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.CommercialReceipts.Commands.CancelCommercialReceipt;

public sealed record CancelCommercialReceiptCommand(Guid Id, string? Reason = null) : ICommand<bool>, IFinanceRequest;
