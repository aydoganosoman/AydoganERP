using System.Text;
using System.Text.RegularExpressions;
using Approvals.Infrastructure.Data;
using Orders.Infrastructure.Data;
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
using Npgsql;
using Shared.Infrastructure.Data;
using SystemReference.Infrastructure.Data;
using SystemReference.Infrastructure.Data.Seed;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Infrastructure.Services;

namespace AydoganERP.WebAPI.Extensions;

public static partial class DatabaseMigrationExtensions
{
    public static readonly string[] AppDbSchemas =
    [
        "idempotency",
        "finance",
        "inventory",
        "customers",
        "company_settings",
        "shared",
        "approvals",
        "orders",
        "einvoice",
        "system"
    ];

    /// <summary>
    /// Applies EF Core migrations, seeds reference/permission/SuperAdmin data, ensures runtime AppDb role grants,
    /// verifies that the runtime AppDb role cannot bypass PostgreSQL RLS, and ensures MinIO buckets exist.
    /// </summary>
    public static async Task InitializeInfrastructureAsync(this WebApplication app)
    {
        var masterMigrationsConnection =
            app.Configuration.GetConnectionString("MasterDbMigrations")
            ?? throw new InvalidOperationException("ConnectionStrings:MasterDbMigrations is not configured.");
        var appMigrationsConnection =
            app.Configuration.GetConnectionString("AppDbMigrations")
            ?? throw new InvalidOperationException("ConnectionStrings:AppDbMigrations is not configured.");
        var masterRuntimeConnection = app.Configuration.GetConnectionString("MasterDb") ?? string.Empty;
        var appRuntimeConnection = app.Configuration.GetConnectionString("AppDb") ?? string.Empty;

        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            var masterDb = Migrate<MasterDbContext>(services, masterMigrationsConnection);
            await NavigationCatalogSeeder.SeedIfEmptyAsync(masterDb);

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
            Migrate<ApprovalsDbContext>(services, appMigrationsConnection);
            Migrate<OrdersDbContext>(services, appMigrationsConnection);
            Migrate<EInvoiceDbContext>(services, appMigrationsConnection);
            Migrate<IdempotencyDbContext>(services, appMigrationsConnection);
        }

        await BranchSnapshotBackfill.RunAsync(masterMigrationsConnection, appMigrationsConnection);
        await CompanySettingsBackfill.RunAsync(masterMigrationsConnection, appMigrationsConnection);
        await CustomerBalanceSnapshotBackfill.RunAsync(appMigrationsConnection);

        if (ShouldGrantRuntimeRole(masterMigrationsConnection, masterRuntimeConnection, out var masterRuntimeRole))
        {
            await EnsureRuntimeRoleGrantsAsync(masterMigrationsConnection, masterRuntimeRole, ["master"]);
        }

        if (ShouldGrantRuntimeRole(appMigrationsConnection, appRuntimeConnection, out var runtimeRole))
        {
            await EnsureRuntimeRoleGrantsAsync(appMigrationsConnection, runtimeRole, AppDbSchemas);
        }

        // RLS does not apply to superusers or BYPASSRLS roles, so refuse to serve requests with one.
        using (var scope = app.Services.CreateScope())
        {
            var runtimeDb = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            var bypassesRls = runtimeDb
                .Database.SqlQueryRaw<bool>(
                    "SELECT (rolsuper OR rolbypassrls) AS \"Value\" FROM pg_roles WHERE rolname = current_user"
                )
                .AsEnumerable()
                .Single();

            if (bypassesRls)
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:AppDb must use a role that cannot bypass row-level security."
                );
            }
        }

        await app.Services.GetRequiredService<MinioBucketInitializer>().EnsureBucketExistsAsync();

        // TEMPORARY: Backfill MinIO folders for pre-existing tenants/companies. Remove once all environments are backfilled.
        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<MinioExistingTenantBackfill>().RunAsync();
        }
    }

    public static bool ShouldGrantRuntimeRole(
        string migrationsConnectionString,
        string runtimeConnectionString,
        out string runtimeRole
    )
    {
        runtimeRole = string.Empty;
        if (string.IsNullOrWhiteSpace(runtimeConnectionString))
        {
            return false;
        }

        var runtimeUsername = new NpgsqlConnectionStringBuilder(runtimeConnectionString).Username;
        if (string.IsNullOrWhiteSpace(runtimeUsername))
        {
            return false;
        }

        var migrationUsername = string.IsNullOrWhiteSpace(migrationsConnectionString)
            ? null
            : new NpgsqlConnectionStringBuilder(migrationsConnectionString).Username;

        if (string.Equals(runtimeUsername, migrationUsername, StringComparison.Ordinal))
        {
            return false;
        }

        runtimeRole = runtimeUsername;
        return true;
    }

    public static string QuoteAndValidateIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) || !PgIdentifierRegex().IsMatch(identifier))
        {
            throw new ArgumentException($"Invalid PostgreSQL identifier: '{identifier}'.", nameof(identifier));
        }

        return $"\"{identifier}\"";
    }

    public static string BuildRuntimeGrantsSql(string runtimeRole, IReadOnlyCollection<string> schemas)
    {
        var quotedRole = QuoteAndValidateIdentifier(runtimeRole);
        var sb = new StringBuilder();

        foreach (var schema in schemas)
        {
            var quotedSchema = QuoteAndValidateIdentifier(schema);
            sb.AppendLine($"GRANT USAGE ON SCHEMA {quotedSchema} TO {quotedRole};");
            sb.AppendLine($"GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA {quotedSchema} TO {quotedRole};");
            sb.AppendLine($"GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA {quotedSchema} TO {quotedRole};");
            sb.AppendLine(
                $"ALTER DEFAULT PRIVILEGES IN SCHEMA {quotedSchema} GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO {quotedRole};"
            );
            sb.AppendLine($"ALTER DEFAULT PRIVILEGES IN SCHEMA {quotedSchema} GRANT USAGE, SELECT ON SEQUENCES TO {quotedRole};");
        }

        return sb.ToString();
    }

    private static async Task EnsureRuntimeRoleGrantsAsync(
        string migrationsConnectionString,
        string runtimeRole,
        IReadOnlyCollection<string> schemas
    )
    {
        var sql = BuildRuntimeGrantsSql(runtimeRole, schemas);
        await using var connection = new NpgsqlConnection(migrationsConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
        Console.WriteLine($"[Grants] Ensured runtime privileges for role '{runtimeRole}' on {schemas.Count} AppDb schemas.");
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

    [GeneratedRegex("^[a-zA-Z_][a-zA-Z0-9_$]*$")]
    private static partial Regex PgIdentifierRegex();
}
