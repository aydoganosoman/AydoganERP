namespace CompanySettings.Contracts;

/// <summary>Cross-module batch read interface for company bank accounts owned by CompanySettings.</summary>
public interface ICompanyBankAccountReader
{
    Task<IReadOnlyDictionary<Guid, CompanyBankAccountSummary>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);
}
