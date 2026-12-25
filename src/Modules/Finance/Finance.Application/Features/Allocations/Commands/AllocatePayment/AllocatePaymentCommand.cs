using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.Allocations.Dtos;

namespace Finance.Application.Features.Allocations.Commands.AllocatePayment;

public sealed record AllocatePaymentCommand(
    Guid TransactionId,
    IReadOnlyList<AllocationItem> Items) : ICommand<IReadOnlyList<PaymentAllocationDto>>, IFinanceRequest;
