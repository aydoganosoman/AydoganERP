using BuildingBlocks.Domain.Common;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.BankAccounts.Dtos;

public record BankAccountDto(
    Guid Id,
    string BankName,
    string? BranchName,
    string? AccountNo,
    string? AccountName,
    string Iban,
    string? SwiftCode,
    CurrencyCode Currency,
    bool IsActive)
{
    public static BankAccountDto From(CompanyBankAccount a) =>
        new(a.Id, a.BankName, a.BranchName, a.AccountNo, a.AccountName, a.Iban, a.SwiftCode, a.Currency, a.IsActive);
}
