using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace AydoganERP.WebAPI.Observability.HealthChecks;

public sealed class PostgresHealthCheck : IHealthCheck
{
    private readonly string _connectionString;
    private readonly string _name;

    public PostgresHealthCheck(string connectionString, string name)
    {
        _connectionString = connectionString;
        _name = name;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var data = new Dictionary<string, object>();
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(_connectionString);
            if (!string.IsNullOrWhiteSpace(builder.Host))
            {
                data["host"] = builder.Host;
            }
            if (!string.IsNullOrWhiteSpace(builder.Database))
            {
                data["database"] = builder.Database;
            }
        }
        catch
        {
            // Ignore malformed metadata extraction; opening the connection will report the real error.
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

        try
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync(timeoutCts.Token);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(timeoutCts.Token);

            return HealthCheckResult.Healthy($"PostgreSQL ({_name}) erişilebilir.", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"PostgreSQL ({_name}) erişilemiyor.", ex, data);
        }
    }
}
