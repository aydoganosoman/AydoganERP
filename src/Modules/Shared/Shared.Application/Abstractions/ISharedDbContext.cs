using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Shared.Domain.Entities;

namespace Shared.Application.Abstractions;

public interface ISharedDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Group> Groups { get; }
    DbSet<Folder> Folders { get; }
    DbSet<TagGroup> TagGroups { get; }
    DbSet<Tag> Tags { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
