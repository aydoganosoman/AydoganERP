using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.BankAccounts.Common;
using CompanySettings.Application.Features.BankAccounts.Dtos;

namespace CompanySettings.Application.Features.BankAccounts.Commands.UpdateBankAccount;

public record UpdateBankAccountCommand(
    Guid Id,
    string BankName,
    string Iban,
    CurrencyCode Currency = CurrencyCode.Try,
    string? BranchName = null,
    string? AccountNo = null,
    string? AccountName = null,
    string? SwiftCode = null,
    bool IsActive = true) : ICommand<BankAccountDto>, ICompanySettingsRequest, IBankAccountDetails;
