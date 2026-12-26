using System.Data.Common;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Contracts;

/// <summary>
/// Issues document numbers in the GİB layout: three-character series, four-digit year and a
/// nine-digit sequence that restarts every year (ABC2026000000001).
/// </summary>
public interface IDocumentNumberAllocator
{
    /// <summary>
    /// Takes the next number inside the caller's transaction, so a rolled-back document gives
    /// its number back and no gap appears. The transaction must belong to a tenant- and
    /// company-scoped context on the business database. Uses the type's default series unless
    /// a series is named.
    /// </summary>
    Task<string> AllocateAsync(DocumentType documentType, int year, DbTransaction transaction,
        Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the number the series gives next in a year, for a company that continues numbering begun elsewhere.
    /// Before the year's first document any number fits; afterwards it can only move forward. False when refused.
    /// </summary>
    Task<bool> SetNextNumberAsync(Guid seriesId, int year, long nextNumber, DbTransaction transaction,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The number <see cref="AllocateAsync"/> would give now, without taking it; null when no active series fits.
    /// Another document issued in between takes it first, so it is shown, never printed.
    /// </summary>
    Task<string?> PeekAsync(DocumentType documentType, int year, DbTransaction transaction,
        Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default);
}

/// <summary>Company settings that other modules read while they run inside their own transaction.</summary>
public interface IStockSettings
{
    /// <summary>
    /// Whether issuing and cancelling documents moves the company's stock. On for a company that has not chosen.
    /// </summary>
    Task<bool> StockFollowsDocumentsAsync(DbTransaction transaction, CancellationToken cancellationToken = default);

    /// <summary>
    /// What happens when a movement would push stock below zero. Defaults to <see cref="NegativeStockPolicy.Warn"/>.
    /// </summary>
    Task<NegativeStockPolicy> NegativeStockPolicyAsync(DbTransaction transaction, CancellationToken cancellationToken = default);
}

public interface IBarcodeSettings
{
    /// <summary>The company's GS1 prefix for the EAN-13 numbers it generates; null when it has none.</summary>
    Task<string?> Ean13PrefixAsync(DbTransaction transaction, CancellationToken cancellationToken = default);
}
