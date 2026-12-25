using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Storage;
using CompanySettings.Infrastructure.Data;
using Customers.Infrastructure.Data;
using EInvoice.Infrastructure.Data;
using Finance.Infrastructure.Data;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Data;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;

namespace AydoganERP.WebAPI.Extensions;

public static class DatabaseMigrationExtensions
{
    /// <summary>
    /// Applies EF Core migrations, seeds reference/permission/SuperAdmin data, verifies that the runtime
    /// AppDb role cannot bypass PostgreSQL RLS, and ensures MinIO buckets exist.
    /// </summary>
    public static async Task InitializeInfrastructureAsync(this WebApplication app)
    {
        var masterMigrationsConnection = app.Configuration.GetConnectionString("MasterDbMigrations")
            ?? throw new InvalidOperationException("ConnectionStrings:MasterDbMigrations is not configured.");
        var appMigrationsConnection = app.Configuration.GetConnectionString("AppDbMigrations")
            ?? throw new InvalidOperationException("ConnectionStrings:AppDbMigrations is not configured.");

        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            Migrate<MasterDbContext>(services, masterMigrationsConnection);

            var identityDb = Migrate<IdentityDbContext>(services, masterMigrationsConnection);
            PermissionSeeder.Seed(identityDb);
            SeedSuperAdmin(identityDb, services.GetRequiredService<IPasswordHasher>(), app.Configuration);

            var referenceDb = Migrate<SystemReferenceDbContext>(services, appMigrationsConnection);
            var placesAdded = PlaceSeed.Apply(referenceDb);
            if (placesAdded > 0)
            {
                Console.WriteLine($"[Seed] Seeded lookup data (Cities & Districts): {placesAdded} rows added");
            }

            Migrate<CustomerDbContext>(services, appMigrationsConnection);
            Migrate<CompanySettingsDbContext>(services, appMigrationsConnection);
            Migrate<InventoryDbContext>(services, appMigrationsConnection);
            Migrate<FinanceDbContext>(services, appMigrationsConnection);
            Migrate<SharedDbContext>(services, appMigrationsConnection);
            Migrate<EInvoiceDbContext>(services, appMigrationsConnection);
            Migrate<IdempotencyDbContext>(services, appMigrationsConnection);
        }

        // RLS does not apply to superusers or BYPASSRLS roles, so refuse to serve requests with one.
        using (var scope = app.Services.CreateScope())
        {
            var runtimeDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            var bypassesRls = runtimeDb.Database
                .SqlQueryRaw<bool>("SELECT (rolsuper OR rolbypassrls) AS \"Value\" FROM pg_roles WHERE rolname = current_user")
                .AsEnumerable()
                .Single();

            if (bypassesRls)
            {
                throw new InvalidOperationException("ConnectionStrings:AppDb must use a role that cannot bypass row-level security.");
            }
        }

        await app.Services.GetRequiredService<MinioBucketInitializer>().EnsureBucketExistsAsync();

        // TEMPORARY: Backfill MinIO folders for pre-existing tenants/companies. Remove once all environments are backfilled.
        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<MinioExistingTenantBackfill>().RunAsync();
        }
    }

    private static TContext Migrate<TContext>(IServiceProvider services, string connectionString)
        where TContext : DbContext
    {
        var db = services.GetRequiredService<TContext>();
        db.Database.SetConnectionString(connectionString);
        db.Database.Migrate();
        return db;
    }

    private static void SeedSuperAdmin(IdentityDbContext identityDb, IPasswordHasher passwordHasher, IConfiguration configuration)
    {
        var email = configuration["Seed:SuperAdminEmail"];
        var password = configuration["Seed:SuperAdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            Console.WriteLine("[Seed] SuperAdmin skipped: Seed:SuperAdminEmail/Seed:SuperAdminPassword are not configured.");
            return;
        }

        if (!identityDb.Users.Any(u => u.Email == email))
        {
            var superAdminUser = new User(Guid.NewGuid(), email, passwordHasher.HashPassword(password), isGlobalSuperAdmin: true);
            identityDb.Users.Add(superAdminUser);
            identityDb.SaveChanges();
            Console.WriteLine($"[Seed] Seeded SuperAdmin user: {email}");
        }
    }
}
