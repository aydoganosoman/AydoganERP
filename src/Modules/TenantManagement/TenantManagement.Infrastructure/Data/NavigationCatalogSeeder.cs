using Microsoft.EntityFrameworkCore;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Infrastructure.Data;

public static class NavigationCatalogSeeder
{
    public static async Task SeedIfEmptyAsync(MasterDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.NavigationGroups.AnyAsync(cancellationToken)
            || await db.NavigationModules.AnyAsync(cancellationToken))
        {
            return;
        }

        var groups = NavigationCatalogDefaults.CreateDefaultGroups();
        var modules = NavigationCatalogDefaults.CreateDefaultModules();

        db.NavigationGroups.AddRange(groups);
        db.NavigationModules.AddRange(modules);
        await db.SaveChangesAsync(cancellationToken);

        Console.WriteLine($"[Seed] Seeded navigation catalog: {groups.Count} groups, {modules.Count} modules.");
    }
}
