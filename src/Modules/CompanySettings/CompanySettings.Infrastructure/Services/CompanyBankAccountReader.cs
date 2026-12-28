using CompanySettings.Application.Abstractions;
using CompanySettings.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Infrastructure.Services;

public sealed class CompanyBankAccountReader(ICompanySettingsDbContext db) : ICompanyBankAccountReader
{
    public async Task<IReadOnlyDictionary<Guid, CompanyBankAccountSummary>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, CompanyBankAccountSummary>();
        }

        var distinctIds = ids.Distinct().ToArray();

        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var rows = await db.BankAccounts
                .AsNoTracking()
                .Where(b => distinctIds.Contains(b.Id))
                .Select(b => new CompanyBankAccountSummary(
                    b.Id,
                    b.BankName,
                    b.BranchName,
                    b.Iban,
                    b.Currency,
                    b.IsActive))
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(r => r.Id);
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }
}
