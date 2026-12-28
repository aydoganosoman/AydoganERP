using System.Text.Json;
using Npgsql;

namespace AydoganERP.WebAPI.Extensions;

/// <summary>
/// Idempotently populates customers.customer_balance_snapshots from existing finance ledger entries and
/// per-currency balances on startup so pre-existing databases immediately show balances on GET /api/customers.
/// </summary>
public static class CustomerBalanceSnapshotBackfill
{
    public static async Task RunAsync(string appMigrationsConnection, CancellationToken ct = default)
    {
        var totals = new Dictionary<(Guid TenantId, Guid CompanyId, Guid CustomerId), (decimal Debit, decimal Credit, DateTime UpdatedAt)>();
        var byCurrency = new Dictionary<(Guid TenantId, Guid CompanyId, Guid CustomerId), List<CurrencyRow>>();

        await using var conn = new NpgsqlConnection(appMigrationsConnection);
        await conn.OpenAsync(ct);

        await using (var cmd = new NpgsqlCommand(
            """
            SELECT "TenantId", "CompanyId", "CustomerId",
                   COALESCE(SUM(CASE WHEN "Direction" = 1 THEN "TryAmount" ELSE 0 END), 0) AS "Debit",
                   COALESCE(SUM(CASE WHEN "Direction" = 2 THEN "TryAmount" ELSE 0 END), 0) AS "Credit",
                   MAX("CreatedAtUtc") AS "UpdatedAt"
            FROM finance.customer_ledger_entries
            GROUP BY "TenantId", "CompanyId", "CustomerId"
            """, conn))
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                totals[(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2))] =
                    (reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDateTime(5));
            }
        }

        if (totals.Count == 0)
        {
            return;
        }

        await using (var cmd = new NpgsqlCommand(
            """
            SELECT "TenantId", "CompanyId", "CustomerId", "Currency", "DebitTotal", "CreditTotal", "Balance"
            FROM finance.customer_balances
            """, conn))
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var key = (reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2));
                if (!byCurrency.TryGetValue(key, out var list))
                {
                    list = [];
                    byCurrency[key] = list;
                }

                list.Add(new CurrencyRow(reader.GetString(3), reader.GetDecimal(4), reader.GetDecimal(5), reader.GetDecimal(6)));
            }
        }

        const string upsert = """
            INSERT INTO customers.customer_balance_snapshots
                ("CustomerId", "TenantId", "CompanyId", "DebitTotal", "CreditTotal", "Balance", "CurrencyBalances", "Version", "UpdatedAtUtc")
            VALUES (@customerId, @tenantId, @companyId, @debit, @credit, @balance, @currencies::jsonb, @version, @updatedAt)
            ON CONFLICT ("CustomerId") DO NOTHING;
            """;

        foreach (var (key, val) in totals)
        {
            var json = JsonSerializer.Serialize(byCurrency.GetValueOrDefault(key) ?? []);
            var updatedAt = DateTime.SpecifyKind(val.UpdatedAt, DateTimeKind.Utc);
            await using var cmd = new NpgsqlCommand(upsert, conn);
            cmd.Parameters.AddWithValue("customerId", key.CustomerId);
            cmd.Parameters.AddWithValue("tenantId", key.TenantId);
            cmd.Parameters.AddWithValue("companyId", key.CompanyId);
            cmd.Parameters.AddWithValue("debit", val.Debit);
            cmd.Parameters.AddWithValue("credit", val.Credit);
            cmd.Parameters.AddWithValue("balance", val.Debit - val.Credit);
            cmd.Parameters.AddWithValue("currencies", json);
            cmd.Parameters.AddWithValue("version", updatedAt.Ticks);
            cmd.Parameters.AddWithValue("updatedAt", updatedAt);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private sealed record CurrencyRow(string Currency, decimal DebitTotal, decimal CreditTotal, decimal Balance);
}
