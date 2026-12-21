using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Features.BankAccounts.Commands.DeleteBankAccount;

public record DeleteBankAccountCommand(Guid Id) : ICommand<bool>, ICompanySettingsRequest;
