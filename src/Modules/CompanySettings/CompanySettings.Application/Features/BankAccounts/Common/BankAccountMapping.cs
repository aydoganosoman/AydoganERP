using BuildingBlocks.Application.Common.Validation;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.BankAccounts.Common;

internal static class BankAccountMapping
{
    public static void Apply(this CompanyBankAccount account, IBankAccountDetails d) =>
        account.Update(d.BankName, Iban.Normalize(d.Iban), d.Currency, d.BranchName, d.AccountNo, d.AccountName, d.SwiftCode, d.IsActive);
}
