using Npgsql;

namespace AydoganERP.WebAPI.Extensions;

/// <summary>
/// Idempotently copies master.branches into inventory.branch_snapshots and finance.branch_snapshots
/// so pre-existing databases have populated read models immediately on first boot.
/// </summary>
public static class BranchSnapshotBackfill
{
    public static async Task RunAsync(string masterMigrationsConnection, string appMigrationsConnection, CancellationToken ct = default)
    {
        var branches = new List<(Guid Id, Guid TenantId, Guid CompanyId, string Code, string Name, bool IsDefault, bool IsActive, long Version, DateTime UpdatedAt)>();

        await using (var masterConn = new NpgsqlConnection(masterMigrationsConnection))
        {
            await masterConn.OpenAsync(ct);
            await using var readCmd = new NpgsqlCommand(
                """
                SELECT "Id", "TenantId", "CompanyId", "Code", "Name", "IsDefault", ("Status" = 0) AS "IsActive", "Version", "UpdatedAt"
                FROM master.branches
                """, masterConn);
            await using var reader = await readCmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                branches.Add((
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetGuid(2),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetBoolean(5),
                    reader.GetBoolean(6),
                    reader.GetInt64(7),
                    reader.GetDateTime(8)));
            }
        }

        if (branches.Count == 0)
        {
            return;
        }

        await using var appConn = new NpgsqlConnection(appMigrationsConnection);
        await appConn.OpenAsync(ct);

        const string insertInventory = """
            INSERT INTO inventory.branch_snapshots ("Id", "TenantId", "CompanyId", "Code", "Name", "IsDefault", "IsActive", "Version", "UpdatedAtUtc")
            VALUES (@id, @tenantId, @companyId, @code, @name, @isDefault, @isActive, @version, @updatedAt)
            ON CONFLICT ("Id") DO NOTHING;
            """;

        const string insertFinance = """
            INSERT INTO finance.branch_snapshots ("Id", "TenantId", "CompanyId", "Code", "Name", "IsDefault", "IsActive", "Version", "UpdatedAtUtc")
            VALUES (@id, @tenantId, @companyId, @code, @name, @isDefault, @isActive, @version, @updatedAt)
            ON CONFLICT ("Id") DO NOTHING;
            """;

        foreach (var b in branches)
        {
            await ExecuteUpsertAsync(appConn, insertInventory, b, ct);
            await ExecuteUpsertAsync(appConn, insertFinance, b, ct);
        }
    }

    private static async Task ExecuteUpsertAsync(
        NpgsqlConnection conn,
        string sql,
        (Guid Id, Guid TenantId, Guid CompanyId, string Code, string Name, bool IsDefault, bool IsActive, long Version, DateTime UpdatedAt) b,
        CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", b.Id);
        cmd.Parameters.AddWithValue("tenantId", b.TenantId);
        cmd.Parameters.AddWithValue("companyId", b.CompanyId);
        cmd.Parameters.AddWithValue("code", b.Code);
        cmd.Parameters.AddWithValue("name", b.Name);
        cmd.Parameters.AddWithValue("isDefault", b.IsDefault);
        cmd.Parameters.AddWithValue("isActive", b.IsActive);
        cmd.Parameters.AddWithValue("version", b.Version);
        cmd.Parameters.AddWithValue("updatedAt", DateTime.SpecifyKind(b.UpdatedAt, DateTimeKind.Utc));
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
