using System.Data.Common;
using CompanySettings.Contracts;
using Npgsql;

namespace CompanySettings.Infrastructure.Services;

public class BarcodeSettings : IBarcodeSettings
{
    // RLS limits the read to the caller's company.
    private const string Sql = """SELECT "Ean13Prefix" FROM company_settings.company_defaults LIMIT 1""";

    public async Task<string?> Ean13PrefixAsync(DbTransaction transaction, CancellationToken cancellationToken = default)
    {
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        await using var command = new NpgsqlCommand(Sql, connection, (NpgsqlTransaction)transaction);
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }
}
