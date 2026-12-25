using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Accounts.Commands.SetAccountActive;

public sealed record SetAccountActiveCommand(Guid Id, bool IsActive) : ICommand<bool>, IFinanceRequest;
