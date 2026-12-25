using System.Data.Common;
using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Npgsql;
using Inventory.Domain.Enums;

namespace Inventory.Infrastructure.Services;

public class BarcodeSequences : IBarcodeSequences
{
    // One statement, so two requests asking at once wait on the row and get different numbers.
    private const string Sql = """
        INSERT INTO inventory.barcode_sequences AS s ("Id", "TenantId", "CompanyId", "Symbology", "Prefix", "LastValue")
        VALUES (gen_random_uuid(),
                NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                NULLIF(current_setting('app.current_company_id', true), '')::uuid,
                @symbology, @prefix, @start)
        ON CONFLICT ("TenantId", "CompanyId", "Symbology", "Prefix") DO UPDATE SET "LastValue" = s."LastValue" + 1
        RETURNING "LastValue"
        """;

    public async Task<long> NextAsync(DbTransaction transaction, BarcodeSymbology symbology, string prefix, long startAt, CancellationToken cancellationToken)
    {
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        await using var command = new NpgsqlCommand(Sql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("symbology", (int)symbology);
        command.Parameters.AddWithValue("prefix", prefix);
        command.Parameters.AddWithValue("start", startAt);
        return (long)(await command.ExecuteScalarAsync(cancellationToken))!;
    }
}
