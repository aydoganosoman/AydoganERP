using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Accounts.Commands.DeleteAccount;

public sealed record DeleteAccountCommand(Guid Id) : ICommand<bool>, IFinanceRequest;
