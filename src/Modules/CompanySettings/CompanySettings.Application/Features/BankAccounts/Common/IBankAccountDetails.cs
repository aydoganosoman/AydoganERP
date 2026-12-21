using BuildingBlocks.Domain.Common;

namespace CompanySettings.Application.Features.BankAccounts.Common;

public interface IBankAccountDetails
{
    string BankName { get; }
    string Iban { get; }
    CurrencyCode Currency { get; }
    string? BranchName { get; }
    string? AccountNo { get; }
    string? AccountName { get; }
    string? SwiftCode { get; }
    bool IsActive { get; }
}
