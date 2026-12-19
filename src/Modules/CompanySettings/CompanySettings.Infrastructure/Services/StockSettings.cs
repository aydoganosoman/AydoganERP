using System.Data.Common;
using CompanySettings.Contracts;
using Npgsql;

namespace CompanySettings.Infrastructure.Services;

public class StockSettings : IStockSettings
{
    // RLS limits the read to the caller's company; no row means the company has not chosen, which is on.
    private const string Sql = """SELECT "StockFollowsDocuments" FROM company_settings.company_defaults LIMIT 1""";

    public async Task<bool> StockFollowsDocumentsAsync(DbTransaction transaction, CancellationToken cancellationToken = default)
    {
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        await using var command = new NpgsqlCommand(Sql, connection, (NpgsqlTransaction)transaction);
        return await command.ExecuteScalarAsync(cancellationToken) is not bool follows || follows;
    }
}
