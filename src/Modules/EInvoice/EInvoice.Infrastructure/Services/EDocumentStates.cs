using EInvoice.Domain;
using EInvoice.Infrastructure.Data;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using EInvoice.Domain.Enums;
using Finance.Contracts.Enums;

namespace EInvoice.Infrastructure.Services;

/// <summary>The submissions of the current company, as Finance lists show them.</summary>
public class EDocumentStates : IEDocumentStates
{
    private readonly EInvoiceDbContext _db;

    public EDocumentStates(EInvoiceDbContext db) => _db = db;

    public async Task<IReadOnlyList<EDocumentState>> GetAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default
    )
    {
        if (documentIds.Count == 0)
        {
            return [];
        }

        var ids = documentIds.ToList();
        return await InTransactionAsync(
            () =>
                _db
                    .Submissions.AsNoTracking()
                    .Where(s => ids.Contains(s.InvoiceId))
                    .Select(s => new EDocumentState(
                        s.InvoiceId,
                        (EDocumentSubmissionStatus)(int)s.Status,
                        s.ProviderStatus,
                        s.Detail,
                        s.QueuedAt,
                        s.SentAt
                    ))
                    .ToListAsync(cancellationToken),
            cancellationToken
        );
    }

    public async Task<IReadOnlyList<Guid>> FindAsync(
        IReadOnlyCollection<EDocumentSubmissionStatus>? statuses,
        CancellationToken cancellationToken = default
    )
    {
        var query = _db.Submissions.AsNoTracking();
        if (statuses is not null)
        {
            var wanted = statuses.Select(s => (SubmissionStatus)(int)s).ToList();
            query = query.Where(s => wanted.Contains(s.Status));
        }

        return await InTransactionAsync(() => query.Select(s => s.InvoiceId).ToListAsync(cancellationToken), cancellationToken);
    }

    // RLS only shows rows inside a transaction; join the caller's when there is one.
    private async Task<T> InTransactionAsync<T>(Func<Task<T>> read, CancellationToken cancellationToken)
    {
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            return await read();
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
