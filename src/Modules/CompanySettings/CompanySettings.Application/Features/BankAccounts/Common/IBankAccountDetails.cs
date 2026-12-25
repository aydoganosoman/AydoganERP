namespace CompanySettings.Application.Features.BankAccounts.Common;

public interface IBankAccountDetails
{
    string BankName { get; }
    string Iban { get; }
    string Currency { get; }
    string? BranchName { get; }
    string? AccountNo { get; }
    string? AccountName { get; }
    string? SwiftCode { get; }
    bool IsActive { get; }
}
