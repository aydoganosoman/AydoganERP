using BuildingBlocks.Application.Common.Exceptions;
using Finance.Application.Abstractions;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Despatches.Common;

internal static class DespatchQueries
{
    public static async Task<Despatch> LoadAsync(IFinanceDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Despatches.Include(d => d.Lines).FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
        ?? throw new NotFoundException(nameof(Despatch), id);
}
