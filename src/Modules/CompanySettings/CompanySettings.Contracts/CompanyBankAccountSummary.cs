namespace CompanySettings.Contracts;

/// <summary>Compact company bank account summary shared across modules.</summary>
public sealed record CompanyBankAccountSummary(
    Guid Id,
    string BankName,
    string? BranchName,
    string Iban,
    string Currency,
    bool IsActive);
