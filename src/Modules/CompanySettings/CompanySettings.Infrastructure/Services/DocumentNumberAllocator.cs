using System.Data.Common;
using BuildingBlocks.Application.Common.Exceptions;
using CompanySettings.Contracts;
using FluentValidation.Results;
using Npgsql;
using CompanySettings.Contracts.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace CompanySettings.Infrastructure.Services;

public class DocumentNumberAllocator : IDocumentNumberAllocator
{
    private const long MaxSequence = 999_999_999;

    // RLS limits both statements to the caller's company and visible branches; when picking a default
    // series, prefer the target branch's default and fall back to the company-wide (BranchId IS NULL) default.
    private const string FindSeriesSql = """
        SELECT "Id", "Prefix" FROM company_settings.document_series
        WHERE "DocumentType" = @type AND "IsActive"
          AND (
              (@series::uuid IS NOT NULL AND "Id" = @series::uuid)
              OR (@series::uuid IS NULL AND "IsDefault"
                  AND ("BranchId" IS NULL OR "BranchId" = COALESCE(@branch::uuid, NULLIF(current_setting('app.current_branch_id', true), '')::uuid)))
          )
        ORDER BY ("BranchId" IS NOT NULL) DESC
        LIMIT 1
        """;

    // A single UPSERT takes the row lock, so concurrent callers queue instead of sharing a number.
    private const string NextNumberSql = """
        INSERT INTO company_settings.document_series_counters ("SeriesId", "Year", "LastNumber", "TenantId", "CompanyId")
        VALUES (@series, @year, 1,
                NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                NULLIF(current_setting('app.current_company_id', true), '')::uuid)
        ON CONFLICT ("SeriesId", "Year")
        DO UPDATE SET "LastNumber" = company_settings.document_series_counters."LastNumber" + 1
        RETURNING "LastNumber"
        """;

    private const string LastNumberSql = """
        SELECT "LastNumber" FROM company_settings.document_series_counters
        WHERE "SeriesId" = @series AND "Year" = @year
        """;

    // One statement, so a document being issued at the same moment cannot end up sharing a number.
    private const string SetNextNumberSql = """
        INSERT INTO company_settings.document_series_counters AS c ("SeriesId", "Year", "LastNumber", "StartNumber", "TenantId", "CompanyId")
        VALUES (@series, @year, @next - 1, @next,
                NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                NULLIF(current_setting('app.current_company_id', true), '')::uuid)
        ON CONFLICT ("SeriesId", "Year")
        DO UPDATE SET "LastNumber" = @next - 1,
                      "StartNumber" = CASE WHEN c."LastNumber" >= c."StartNumber" THEN c."StartNumber" ELSE @next END
        WHERE c."LastNumber" < c."StartNumber" OR c."LastNumber" < @next
        """;

    public async Task<bool> SetNextNumberAsync(Guid seriesId, int year, long nextNumber, DbTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        await using var set = new NpgsqlCommand(SetNextNumberSql, Connection(transaction), (NpgsqlTransaction)transaction);
        set.Parameters.AddWithValue("series", seriesId);
        set.Parameters.AddWithValue("year", year);
        set.Parameters.AddWithValue("next", nextNumber);
        return await set.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<string?> PeekAsync(DocumentType documentType, int year, DbTransaction transaction,
        Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 9999)
        {
            throw Rejected(nameof(year), "Yıl dört haneli olmalı.");
        }

        var connection = Connection(transaction);
        if (await FindSeriesAsync(connection, transaction, documentType, seriesId, branchId, cancellationToken) is not { } series)
        {
            return null;
        }

        var (id, prefix) = series;
        await using var last = new NpgsqlCommand(LastNumberSql, connection, (NpgsqlTransaction)transaction);
        last.Parameters.AddWithValue("series", id);
        last.Parameters.AddWithValue("year", year);
        var number = (await last.ExecuteScalarAsync(cancellationToken) is long value ? value : 0) + 1;
        return number > MaxSequence ? null : $"{prefix}{year:D4}{number:D9}";
    }

    public async Task<string> AllocateAsync(DocumentType documentType, int year, DbTransaction transaction,
        Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 9999)
        {
            throw Rejected(nameof(year), "Yıl dört haneli olmalı.");
        }

        var connection = Connection(transaction);
        var (id, prefix) = await FindSeriesAsync(connection, transaction, documentType, seriesId, branchId, cancellationToken)
            ?? throw Rejected(nameof(documentType), seriesId is null
                ? await HasActiveSeriesAsync(connection, transaction, documentType, cancellationToken)
                    ? "Bu belge türü için varsayılan seri seçilmemiş. Ayarlar > Belge Serileri'nden bir seriyi varsayılan yapın."
                    : "Bu belge türü için tanımlı aktif bir belge serisi yok. Ayarlar > Belge Serileri'nden bir seri ekleyin."
                : "Seçilen seri bu belge türü için tanımlı ya da aktif değil.");

        await using var next = new NpgsqlCommand(NextNumberSql, connection, (NpgsqlTransaction)transaction);
        next.Parameters.AddWithValue("series", id);
        next.Parameters.AddWithValue("year", year);
        var number = (long)(await next.ExecuteScalarAsync(cancellationToken))!;

        if (number > MaxSequence)
        {
            throw Rejected(nameof(documentType), "Seri bu yılın tüm numaralarını kullandı.");
        }

        return $"{prefix}{year:D4}{number:D9}";
    }

    private static NpgsqlConnection Connection(DbTransaction transaction) =>
        (NpgsqlConnection)(transaction.Connection
            ?? throw new InvalidOperationException("The transaction has no open connection."));

    private static async Task<(Guid Id, string Prefix)?> FindSeriesAsync(NpgsqlConnection connection, DbTransaction transaction,
        DocumentType documentType, Guid? seriesId, Guid? branchId, CancellationToken cancellationToken)
    {
        await using var find = new NpgsqlCommand(FindSeriesSql, connection, (NpgsqlTransaction)transaction);
        find.Parameters.AddWithValue("type", (int)documentType);
        find.Parameters.AddWithValue("series", (object?)seriesId ?? DBNull.Value);
        find.Parameters.AddWithValue("branch", (object?)branchId ?? DBNull.Value);
        await using var reader = await find.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? (reader.GetGuid(0), reader.GetString(1)) : null;
    }

    private static async Task<bool> HasActiveSeriesAsync(NpgsqlConnection connection, DbTransaction transaction,
        DocumentType documentType, CancellationToken cancellationToken)
    {
        await using var any = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM company_settings.document_series WHERE \"DocumentType\" = @type AND \"IsActive\")",
            connection, (NpgsqlTransaction)transaction);
        any.Parameters.AddWithValue("type", (int)documentType);
        return await any.ExecuteScalarAsync(cancellationToken) is true;
    }

    private static ValidationException Rejected(string field, string message) =>
        new(new[] { new ValidationFailure(field, message) });
}
