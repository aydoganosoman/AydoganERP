using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Dtos;

namespace Finance.Application.Features.Accounts.Commands.SetDefaultAccount;

public sealed record SetDefaultAccountCommand(Guid Id) : ICommand<FinancialAccountDto>, IFinanceRequest;
