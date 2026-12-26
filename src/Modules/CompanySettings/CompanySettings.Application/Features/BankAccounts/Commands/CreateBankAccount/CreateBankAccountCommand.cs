using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;

namespace CompanySettings.Application.Features.BankAccounts.Commands.CreateBankAccount;

public record CreateBankAccountCommand(
    string BankName,
    string Iban,
    string Currency = CurrencyCodes.Default,
    string? BranchName = null,
    string? AccountNo = null,
    string? AccountName = null,
    string? SwiftCode = null,
    bool IsActive = true,
    Guid? BranchId = null) : ICommand<BankAccountDto>, ICompanySettingsRequest, IBankAccountDetails;
