using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Application.Common.Interfaces;

public interface IDomainEventUnitOfWork
{
    Task<int> CommitAsync(DbContext applicationDbContext = null, CancellationToken cancellationToken = default(CancellationToken));
}
