namespace Finance.Application.Features.Allocations.Common;

public sealed record AllocationItem(Guid InvoiceId, decimal Amount);
