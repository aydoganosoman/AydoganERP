using System.Data.Common;
using System.Globalization;
using Inventory.Contracts;
using Inventory.Domain.Entities;
using Npgsql;

namespace Inventory.Infrastructure.Services;

/// <summary>
/// Writes a document's stock movements with plain SQL on the document's own transaction. Both modules use the same database, so
/// this is what makes a document and its stock one unit; the tenant and company come from the transaction's settings, as with
/// document numbers, and row-level security keeps every statement inside the company.
/// </summary>
public class StockPostingService : IStockPosting
{
    private const string ProductsSql = """
        SELECT "Id", "ProductType", "UnitCode", "Sku", "Name" FROM inventory.products WHERE "Id" = ANY(@ids)
        """;

    private const string UnitsSql = """
        SELECT "ProductId", "UnitCode", "Multiplier" FROM inventory.product_units WHERE "ProductId" = ANY(@ids)
        """;

    private const string PostedSql = """
        SELECT "ProductId" FROM inventory.stock_movements WHERE "SourceType" = @type AND "SourceId" = @id
        """;

    private const string InsertSql = """
        INSERT INTO inventory.stock_movements
            ("Id", "ProductId", "Quantity", "UnitCode", "UnitQuantity", "MovementType", "ReferenceDocument", "Notes", "MovedAt",
             "TenantId", "CompanyId", "SourceType", "SourceId")
        VALUES (@movement, @product, @quantity, @unit, @unitQuantity, @kind, @reference, @notes, @movedAt,
                NULLIF(current_setting('app.current_tenant_id', true), '')::uuid,
                NULLIF(current_setting('app.current_company_id', true), '')::uuid, @type, @id)
        """;

    // One statement adds to the balance, so two documents issued together cannot overwrite each other.
    private const string AdjustSql = """
        UPDATE inventory.products SET "StockQuantity" = "StockQuantity" + @quantity WHERE "Id" = @product
        RETURNING "StockQuantity"
        """;

    private const string PostedMovementsSql = """
        SELECT "ProductId", "Quantity", "UnitCode", "UnitQuantity", "MovementType"
        FROM inventory.stock_movements WHERE "SourceType" = @type AND "SourceId" = @id
        """;

    public async Task<StockPostingResult> PostAsync(DbTransaction transaction, StockPosting posting, CancellationToken cancellationToken = default)
    {
        var connection = Connection(transaction);
        var lines = posting.Lines.Where(l => l.Quantity != 0).ToList();
        if (lines.Count == 0)
        {
            return StockPostingResult.None;
        }

        var ids = lines.Select(l => l.ProductId).Distinct().ToArray();
        var products = await ReadProductsAsync(connection, transaction, ids, cancellationToken);
        var units = await ReadUnitsAsync(connection, transaction, ids, cancellationToken);
        var posted = await ReadPostedAsync(connection, transaction, posting.SourceType, posting.SourceId, cancellationToken);
        var warnings = new List<string>();

        foreach (var group in lines.GroupBy(l => l.ProductId))
        {
            // A card that is gone, a service or a product already posted for this document moves nothing.
            if (!products.TryGetValue(group.Key, out var product) || product.ProductType != (int)ProductType.Goods || posted.Contains(group.Key))
            {
                continue;
            }

            if (!TryConvert(group, product, units.GetValueOrDefault(group.Key) ?? [], out var baseQuantity, out var unitCode, out var unitQuantity, out var badUnit))
            {
                warnings.Add($"{product.Sku} ({product.Name}): '{badUnit}' birimi ürün kartında tanımlı değil, stok hareketi oluşmadı. " +
                    "Birimi ürüne ekleyip belgedeki stok hareketini tamamlayın.");
                continue;
            }

            var signed = baseQuantity * (int)posting.Direction;
            await InsertAsync(connection, transaction, posting, group.Key, signed, unitCode, unitQuantity * (int)posting.Direction, cancellationToken);
            var balance = await AdjustAsync(connection, transaction, group.Key, signed, cancellationToken);
            if (balance < 0)
            {
                warnings.Add($"{product.Sku} ({product.Name}): stok {balance.ToString("0.####", CultureInfo.InvariantCulture)} oldu (eksi bakiye).");
            }
        }

        return new StockPostingResult(warnings);
    }

    public async Task<StockPostingResult> ReverseAsync(
        DbTransaction transaction,
        string sourceType,
        Guid sourceId,
        string reversalSourceType,
        string? reference,
        DateTime movedAt,
        CancellationToken cancellationToken = default
    )
    {
        var connection = Connection(transaction);
        var originals = new List<(Guid ProductId, decimal Quantity, string? UnitCode, decimal? UnitQuantity)>();
        await using (var read = new NpgsqlCommand(PostedMovementsSql, connection, (NpgsqlTransaction)transaction))
        {
            read.Parameters.AddWithValue("type", sourceType);
            read.Parameters.AddWithValue("id", sourceId);
            await using var reader = await read.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                originals.Add((reader.GetGuid(0), reader.GetDecimal(1), reader.IsDBNull(2) ? null : reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetDecimal(3)));
            }
        }

        if (originals.Count == 0)
        {
            return StockPostingResult.None;
        }

        var alreadyReversed = await ReadPostedAsync(connection, transaction, reversalSourceType, sourceId, cancellationToken);
        var warnings = new List<string>();
        var reversal = new StockPosting(reversalSourceType, sourceId, reference, StockMovementKind.Adjustment, StockDirection.In, movedAt, []);
        foreach (var original in originals.Where(o => !alreadyReversed.Contains(o.ProductId)))
        {
            var quantity = -original.Quantity;
            await InsertAsync(connection, transaction, reversal, original.ProductId, quantity, original.UnitCode,
                original.UnitQuantity is { } q ? -q : null, cancellationToken);
            await AdjustAsync(connection, transaction, original.ProductId, quantity, cancellationToken);
        }

        return new StockPostingResult(warnings);
    }

    /// <summary>The lines of one product as a base-unit quantity; false when a line's unit is not one the card has.</summary>
    private static bool TryConvert(
        IEnumerable<StockPostingLine> lines,
        ProductRow product,
        IReadOnlyList<UnitRow> units,
        out decimal baseQuantity,
        out string? unitCode,
        out decimal? unitQuantity,
        out string? badUnit
    )
    {
        baseQuantity = 0;
        unitCode = null;
        unitQuantity = null;
        badUnit = null;
        var unitCodes = new HashSet<string?>();
        var entered = 0m;

        foreach (var line in lines)
        {
            var code = line.UnitCode?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code) || code == product.UnitCode)
            {
                baseQuantity += line.Quantity;
                unitCodes.Add(null);
                entered += line.Quantity;
                continue;
            }

            if (units.FirstOrDefault(u => u.UnitCode == code) is not { } unit)
            {
                badUnit = code;
                return false;
            }

            baseQuantity += line.Quantity * unit.Multiplier;
            unitCodes.Add(code);
            entered += line.Quantity;
        }

        baseQuantity = Math.Round(baseQuantity, 4, MidpointRounding.AwayFromZero);

        // The unit the quantity was entered in is kept only when every line used the same further unit.
        if (unitCodes.Count == 1 && unitCodes.First() is { } single)
        {
            unitCode = single;
            unitQuantity = entered;
        }

        return true;
    }

    private static async Task InsertAsync(NpgsqlConnection connection, DbTransaction transaction, StockPosting posting, Guid productId,
        decimal quantity, string? unitCode, decimal? unitQuantity, CancellationToken cancellationToken)
    {
        await using var insert = new NpgsqlCommand(InsertSql, connection, (NpgsqlTransaction)transaction);
        insert.Parameters.AddWithValue("movement", Guid.NewGuid());
        insert.Parameters.AddWithValue("product", productId);
        insert.Parameters.AddWithValue("quantity", quantity);
        insert.Parameters.AddWithValue("unit", (object?)unitCode ?? DBNull.Value);
        insert.Parameters.AddWithValue("unitQuantity", (object?)unitQuantity ?? DBNull.Value);
        insert.Parameters.AddWithValue("kind", (int)posting.Kind);
        insert.Parameters.AddWithValue("reference", (object?)posting.Reference ?? DBNull.Value);
        insert.Parameters.AddWithValue("notes", DBNull.Value);
        insert.Parameters.AddWithValue("movedAt", DateTime.SpecifyKind(posting.MovedAt, DateTimeKind.Utc));
        insert.Parameters.AddWithValue("type", posting.SourceType);
        insert.Parameters.AddWithValue("id", posting.SourceId);
        await insert.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<decimal> AdjustAsync(NpgsqlConnection connection, DbTransaction transaction, Guid productId, decimal quantity,
        CancellationToken cancellationToken)
    {
        await using var adjust = new NpgsqlCommand(AdjustSql, connection, (NpgsqlTransaction)transaction);
        adjust.Parameters.AddWithValue("product", productId);
        adjust.Parameters.AddWithValue("quantity", quantity);
        return (decimal)(await adjust.ExecuteScalarAsync(cancellationToken))!;
    }

    private static async Task<Dictionary<Guid, ProductRow>> ReadProductsAsync(NpgsqlConnection connection, DbTransaction transaction,
        Guid[] ids, CancellationToken cancellationToken)
    {
        var products = new Dictionary<Guid, ProductRow>();
        await using var command = new NpgsqlCommand(ProductsSql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("ids", ids);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            products[reader.GetGuid(0)] = new ProductRow(reader.GetInt32(1), reader.GetString(2).Trim().ToUpperInvariant(), reader.GetString(3), reader.GetString(4));
        }

        return products;
    }

    private static async Task<Dictionary<Guid, List<UnitRow>>> ReadUnitsAsync(NpgsqlConnection connection, DbTransaction transaction,
        Guid[] ids, CancellationToken cancellationToken)
    {
        var units = new Dictionary<Guid, List<UnitRow>>();
        await using var command = new NpgsqlCommand(UnitsSql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("ids", ids);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var productId = reader.GetGuid(0);
            if (!units.TryGetValue(productId, out var list))
            {
                units[productId] = list = [];
            }

            list.Add(new UnitRow(reader.GetString(1).Trim().ToUpperInvariant(), reader.GetDecimal(2)));
        }

        return units;
    }

    private static async Task<HashSet<Guid>> ReadPostedAsync(NpgsqlConnection connection, DbTransaction transaction, string type, Guid id,
        CancellationToken cancellationToken)
    {
        var posted = new HashSet<Guid>();
        await using var command = new NpgsqlCommand(PostedSql, connection, (NpgsqlTransaction)transaction);
        command.Parameters.AddWithValue("type", type);
        command.Parameters.AddWithValue("id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            posted.Add(reader.GetGuid(0));
        }

        return posted;
    }

    private static NpgsqlConnection Connection(DbTransaction transaction) =>
        (NpgsqlConnection)(transaction.Connection ?? throw new InvalidOperationException("The transaction has no open connection."));

    private sealed record ProductRow(int ProductType, string UnitCode, string Sku, string Name);

    private sealed record UnitRow(string UnitCode, decimal Multiplier);
}
