using System.Data.Common;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using CompanySettings.Domain.Entities;
using Npgsql;

namespace CompanySettings.Infrastructure.Services;

public sealed class CodeCounterService : ICodeCounterService
{
    private const string SelectSql = """
        SELECT "Prefix", "DigitLength", "LastNumber", "AutoGenerate"
        FROM company_settings.code_counters
        WHERE "CounterType" = @type
        LIMIT 1
        """;

    private const string AllocateSql = """
        INSERT INTO company_settings.code_counters AS c
            ("Id", "TenantId", "CompanyId", "CounterType", "Prefix", "DigitLength", "LastNumber", "AutoGenerate")
        VALUES
            (gen_random_uuid(),
             NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
             NULLIF(current_setting('app.current_company_id', true), '')::uuid,
             @type, @defaultPrefix, @defaultDigits, 1, true)
        ON CONFLICT ("TenantId", "CompanyId", "CounterType")
        DO UPDATE SET "LastNumber" = c."LastNumber" + 1
        RETURNING "Prefix", "DigitLength", "LastNumber"
        """;

    private const string SyncSql = """
        INSERT INTO company_settings.code_counters AS c
            ("Id", "TenantId", "CompanyId", "CounterType", "Prefix", "DigitLength", "LastNumber", "AutoGenerate")
        VALUES
            (gen_random_uuid(),
             NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
             NULLIF(current_setting('app.current_company_id', true), '')::uuid,
             @type, @defaultPrefix, @defaultDigits, @seq, true)
        ON CONFLICT ("TenantId", "CompanyId", "CounterType")
        DO UPDATE SET "LastNumber" = GREATEST(c."LastNumber", @seq)
        """;

    public async Task<CodeCounterConfig> GetConfigAsync(
        CodeCounterType type,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var (defaultPrefix, defaultDigits, defaultLast, defaultAuto) = CodeCounter.DefaultFor(type);
        if (transaction?.Connection is not NpgsqlConnection connection)
        {
            return new CodeCounterConfig(type, defaultPrefix, defaultDigits, defaultLast, defaultAuto);
        }

        await using var cmd = new NpgsqlCommand(SelectSql, connection, (NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("type", (int)type);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (await reader.ReadAsync(cancellationToken))
        {
            return new CodeCounterConfig(
                type,
                reader.GetString(0),
                reader.GetInt32(1),
                reader.GetInt64(2),
                reader.GetBoolean(3));
        }

        return new CodeCounterConfig(type, defaultPrefix, defaultDigits, defaultLast, defaultAuto);
    }

    public async Task<string> PeekNextCodeAsync(
        CodeCounterType type,
        string? prefixOverride = null,
        long? existingMaxNumber = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync(type, transaction, cancellationToken);
        var prefix = !string.IsNullOrWhiteSpace(prefixOverride)
            ? prefixOverride.Trim().ToUpperInvariant()
            : config.Prefix;

        var baseNumber = string.IsNullOrWhiteSpace(prefixOverride)
            || string.Equals(prefix, config.Prefix, StringComparison.OrdinalIgnoreCase)
                ? Math.Max(config.LastNumber, existingMaxNumber ?? 0L)
                : existingMaxNumber ?? 0L;

        return CodeCounter.Format(prefix, config.DigitLength, baseNumber + 1);
    }

    public async Task<string> AllocateNextCodeAsync(
        CodeCounterType type,
        DbTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        var (defaultPrefix, defaultDigits, _, _) = CodeCounter.DefaultFor(type);

        await using var cmd = new NpgsqlCommand(AllocateSql, connection, (NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("type", (int)type);
        cmd.Parameters.AddWithValue("defaultPrefix", defaultPrefix);
        cmd.Parameters.AddWithValue("defaultDigits", defaultDigits);
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException($"Code counter allocation failed for {type}.");
        }

        return CodeCounter.Format(reader.GetString(0), reader.GetInt32(1), reader.GetInt64(2));
    }

    public async Task SyncLastNumberIfHigherAsync(
        CodeCounterType type,
        string usedCode,
        DbTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        var config = await GetConfigAsync(type, transaction, cancellationToken);
        if (!CodeCounter.TryExtractSequence(config.Prefix, usedCode, out var seq) || seq <= config.LastNumber)
        {
            return;
        }

        var connection = (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));
        var (defaultPrefix, defaultDigits, _, _) = CodeCounter.DefaultFor(type);

        await using var cmd = new NpgsqlCommand(SyncSql, connection, (NpgsqlTransaction)transaction);
        cmd.Parameters.AddWithValue("type", (int)type);
        cmd.Parameters.AddWithValue("defaultPrefix", defaultPrefix);
        cmd.Parameters.AddWithValue("defaultDigits", defaultDigits);
        cmd.Parameters.AddWithValue("seq", seq);
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
