using Finance.Domain.Entities;

namespace Finance.Application.Features.Allocations.Dtos;

public sealed record PaymentAllocationDto(
    Guid Id,
    Guid InvoiceId,
    Guid TransactionId,
    decimal AllocatedAmount,
    string Currency,
    DateTime AllocatedAtUtc)
{
    public static PaymentAllocationDto From(PaymentAllocation allocation) =>
        new(
            allocation.Id,
            allocation.InvoiceId,
            allocation.TransactionId,
            allocation.AllocatedAmount,
            allocation.Currency,
            allocation.AllocatedAtUtc);
}
