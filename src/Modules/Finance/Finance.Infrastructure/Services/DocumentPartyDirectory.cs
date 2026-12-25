using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Services;

public class DocumentPartyDirectory : IDocumentPartyDirectory
{
    /// <summary>A search finds at most this many documents; a longer list means the text is too short.</summary>
    private const int MaxMatches = 5_000;

    private readonly FinanceDbContext _db;

    public DocumentPartyDirectory(FinanceDbContext db) => _db = db;

    public Task<IReadOnlyDictionary<Guid, DocumentPartyName>> GetAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default
    )
    {
        if (documentIds.Count == 0)
        {
            return Task.FromResult<IReadOnlyDictionary<Guid, DocumentPartyName>>(new Dictionary<Guid, DocumentPartyName>());
        }

        var ids = documentIds.ToList();
        return InTransactionAsync<IReadOnlyDictionary<Guid, DocumentPartyName>>(
            async () =>
            {
                var invoices = await _db
                    .Invoices.AsNoTracking()
                    .Where(i => ids.Contains(i.Id))
                    .Select(i => new
                    {
                        i.Id,
                        Name = i.CustomerName ?? i.Party.Name,
                        i.Party.TaxNumber
                    })
                    .ToListAsync(cancellationToken);
                var despatches = await _db
                    .Despatches.AsNoTracking()
                    .Where(d => ids.Contains(d.Id))
                    .Select(d => new
                    {
                        d.Id,
                        Name = d.CustomerName ?? d.Party.Name,
                        d.Party.TaxNumber
                    })
                    .ToListAsync(cancellationToken);

                return invoices.Concat(despatches).ToDictionary(p => p.Id, p => new DocumentPartyName(p.Name, p.TaxNumber));
            },
            cancellationToken
        );
    }

    public Task<IReadOnlyList<Guid>> FindAsync(string text, CancellationToken cancellationToken = default)
    {
        var pattern = "%" + text.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        return InTransactionAsync<IReadOnlyList<Guid>>(
            async () =>
            {
                var invoices = await _db
                    .Invoices.AsNoTracking()
                    .Where(i =>
                        i.InvoiceType == InvoiceType.Outgoing
                        && (
                            EF.Functions.Like((i.CustomerName ?? "").ToLower(), pattern, "\\")
                            || EF.Functions.Like((i.Party.Name ?? "").ToLower(), pattern, "\\")
                            || EF.Functions.Like(i.Party.TaxNumber ?? "", pattern, "\\")
                        )
                    )
                    .Select(i => i.Id)
                    .Take(MaxMatches)
                    .ToListAsync(cancellationToken);
                var despatches = await _db
                    .Despatches.AsNoTracking()
                    .Where(d =>
                        EF.Functions.Like((d.CustomerName ?? "").ToLower(), pattern, "\\")
                        || EF.Functions.Like((d.Party.Name ?? "").ToLower(), pattern, "\\")
                        || EF.Functions.Like(d.Party.TaxNumber ?? "", pattern, "\\")
                    )
                    .Select(d => d.Id)
                    .Take(MaxMatches)
                    .ToListAsync(cancellationToken);
                return invoices.Concat(despatches).ToList();
            },
            cancellationToken
        );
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
