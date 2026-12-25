using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Allocations.Commands.RemoveAllocation;

public sealed record RemoveAllocationCommand(Guid AllocationId) : ICommand<bool>, IFinanceRequest;
