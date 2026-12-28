using CompanySettings.Domain.Entities;
using Npgsql;

namespace AydoganERP.WebAPI.Extensions;

/// <summary>
/// Idempotently seeds default VAT rates (0%, 1%, 10%, 20%) and default Product/Customer code counters
/// for pre-existing companies on startup.
/// </summary>
public static class CompanySettingsBackfill
{
    public static async Task RunAsync(
        string masterMigrationsConnection,
        string appMigrationsConnection,
        CancellationToken ct = default)
    {
        var companies = new List<(Guid TenantId, Guid CompanyId)>();
        await using (var masterConn = new NpgsqlConnection(masterMigrationsConnection))
        {
            await masterConn.OpenAsync(ct);
            await using var cmd = new NpgsqlCommand(
                """SELECT "TenantId", "Id" FROM master.companies""",
                masterConn);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                companies.Add((reader.GetGuid(0), reader.GetGuid(1)));
            }
        }

        if (companies.Count == 0)
        {
            return;
        }

        var defaultVatRates = CompanyVatRate.CreateDefaults();
        var defaultCounters = CodeCounter.CreateDefaults();

        await using var appConn = new NpgsqlConnection(appMigrationsConnection);
        await appConn.OpenAsync(ct);

        const string insertVatRate = """
            INSERT INTO company_settings.vat_rates
                ("Id", "TenantId", "CompanyId", "Code", "Name", "Rate", "OkcDepartmentNo", "IsDefault", "IsActive", "SortOrder")
            SELECT @id, @tenantId, @companyId, @code, @name, @rate, @okcDept, @isDefault, @isActive, @sortOrder
            WHERE NOT EXISTS (
                SELECT 1 FROM company_settings.vat_rates
                WHERE "TenantId" = @tenantId AND "CompanyId" = @companyId
            )
            ON CONFLICT ("TenantId", "CompanyId", "Code") DO NOTHING;
            """;

        const string insertCounter = """
            INSERT INTO company_settings.code_counters
                ("Id", "TenantId", "CompanyId", "CounterType", "Prefix", "DigitLength", "LastNumber", "AutoGenerate")
            VALUES (@id, @tenantId, @companyId, @counterType, @prefix, @digitLength, @lastNumber, @autoGenerate)
            ON CONFLICT ("TenantId", "CompanyId", "CounterType") DO NOTHING;
            """;

        foreach (var (tenantId, companyId) in companies)
        {
            // Check once per company so partially edited companies keep their custom VAT rates untouched.
            await using (var checkCmd = new NpgsqlCommand(
                """SELECT EXISTS (SELECT 1 FROM company_settings.vat_rates WHERE "TenantId" = @t AND "CompanyId" = @c)""",
                appConn))
            {
                checkCmd.Parameters.AddWithValue("t", tenantId);
                checkCmd.Parameters.AddWithValue("c", companyId);
                var hasVatRates = checkCmd.ExecuteScalar() is true;
                if (!hasVatRates)
                {
                    foreach (var v in defaultVatRates)
                    {
                        await using var cmd = new NpgsqlCommand(insertVatRate, appConn);
                        cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                        cmd.Parameters.AddWithValue("tenantId", tenantId);
                        cmd.Parameters.AddWithValue("companyId", companyId);
                        cmd.Parameters.AddWithValue("code", v.Code);
                        cmd.Parameters.AddWithValue("name", v.Name);
                        cmd.Parameters.AddWithValue("rate", v.Rate);
                        cmd.Parameters.AddWithValue("okcDept", (object?)v.OkcDepartmentNo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("isDefault", v.IsDefault);
                        cmd.Parameters.AddWithValue("isActive", v.IsActive);
                        cmd.Parameters.AddWithValue("sortOrder", v.SortOrder);
                        await cmd.ExecuteNonQueryAsync(ct);
                    }
                }
            }

            foreach (var c in defaultCounters)
            {
                await using var cmd = new NpgsqlCommand(insertCounter, appConn);
                cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                cmd.Parameters.AddWithValue("tenantId", tenantId);
                cmd.Parameters.AddWithValue("companyId", companyId);
                cmd.Parameters.AddWithValue("counterType", (int)c.CounterType);
                cmd.Parameters.AddWithValue("prefix", c.Prefix);
                cmd.Parameters.AddWithValue("digitLength", c.DigitLength);
                cmd.Parameters.AddWithValue("lastNumber", c.LastNumber);
                cmd.Parameters.AddWithValue("autoGenerate", c.AutoGenerate);
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
    }
}
