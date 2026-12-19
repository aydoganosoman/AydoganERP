using System.Data.Common;

namespace Inventory.Contracts;

/// <summary>Which way a posting moves stock.</summary>
public enum StockDirection
{
    In = 1,
    Out = -1
}

/// <summary>The kind of movement a document leaves; the numbers are those of the inventory module's movement types.</summary>
public enum StockMovementKind
{
    Purchase = 0,
    Sale = 1,
    ReturnFromCustomer = 2,
    ReturnToSupplier = 3,
    Adjustment = 4
}

/// <summary>One document line: a product, the unit the line is in (null or the base unit's code for the base unit) and its quantity.</summary>
public record StockPostingLine(Guid ProductId, string? UnitCode, decimal Quantity);

/// <summary>
/// The stock a document moves. <paramref name="SourceType"/> and <paramref name="SourceId"/> name the document: posting the same
/// document twice moves nothing the second time.
/// </summary>
public record StockPosting(
    string SourceType,
    Guid SourceId,
    string? Reference,
    StockMovementKind Kind,
    StockDirection Direction,
    DateTime MovedAt,
    IReadOnlyList<StockPostingLine> Lines
);

/// <summary>What was left out or needs a look. A warning never stops the document that caused it.</summary>
public record StockPostingResult(IReadOnlyList<string> Warnings)
{
    public static StockPostingResult None { get; } = new([]);
}

/// <summary>
/// Moves a company's stock for a document, inside the caller's transaction so the document and its stock commit or roll
/// back together. The transaction must belong to a tenant- and company-scoped context on the business database.
/// Implemented by the inventory module.
/// </summary>
public interface IStockPosting
{
    /// <summary>
    /// Adds one movement per goods product on the lines (services and lines without a product are left out). A product whose line
    /// unit the card does not have is left out whole, with a warning. Stock may go below zero; that is a warning too.
    /// </summary>
    Task<StockPostingResult> PostAsync(DbTransaction transaction, StockPosting posting, CancellationToken cancellationToken = default);

    /// <summary>Undoes what a document posted with equal and opposite movements of its own. Nothing posted, nothing undone.</summary>
    Task<StockPostingResult> ReverseAsync(
        DbTransaction transaction,
        string sourceType,
        Guid sourceId,
        string reversalSourceType,
        string? reference,
        DateTime movedAt,
        CancellationToken cancellationToken = default
    );
}
