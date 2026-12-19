using System.Data.Common;
using CompanySettings.Contracts;
using Finance.Domain.Entities;
using Inventory.Contracts;

namespace Finance.Application.Abstractions;

/// <summary>
/// Moves stock when an invoice or despatch is issued and gives it back when an invoice is cancelled, on the request's own
/// transaction. It does nothing when the company has turned the setting off or the inventory module is not there.
/// </summary>
public class DocumentStock
{
    private readonly IStockPosting? _stock;
    private readonly IStockSettings? _settings;

    public DocumentStock(IEnumerable<IStockPosting> stock, IEnumerable<IStockSettings> settings)
    {
        _stock = stock.FirstOrDefault();
        _settings = settings.FirstOrDefault();
    }

    /// <summary>
    /// What an issued invoice does to stock: a sale takes it out, a purchase brings it in, and a return does the opposite of
    /// the invoice it returns. An invoice that bills despatches takes none: they did.
    /// </summary>
    public async Task<IReadOnlyList<string>> PostInvoiceAsync(
        Invoice invoice,
        bool billsDespatches,
        DbTransaction transaction,
        CancellationToken cancellationToken
    )
    {
        if (billsDespatches || !await EnabledAsync(transaction, cancellationToken))
        {
            return [];
        }

        var outgoing = invoice.InvoiceType == InvoiceType.Outgoing;
        var returned = invoice.Kind == InvoiceKind.Return;
        var (kind, direction) = (outgoing, returned) switch
        {
            (true, false) => (StockMovementKind.Sale, StockDirection.Out),
            (true, true) => (StockMovementKind.ReturnFromCustomer, StockDirection.In),
            (false, false) => (StockMovementKind.Purchase, StockDirection.In),
            (false, true) => (StockMovementKind.ReturnToSupplier, StockDirection.Out)
        };

        var posting = new StockPosting(
            StockSources.Invoice,
            invoice.Id,
            invoice.DocumentNumber,
            kind,
            direction,
            TurkeyTime.InstantOf(invoice.InvoiceDate, invoice.IssueTime),
            invoice.Lines.Where(l => l.ProductId.HasValue).Select(l => new StockPostingLine(l.ProductId!.Value, l.UnitCode, l.Quantity)).ToList()
        );
        return (await _stock!.PostAsync(transaction, posting, cancellationToken)).Warnings;
    }

    /// <summary>Whether issuing moves this company's stock now: the inventory module is there and the company has not turned it off.</summary>
    public Task<bool> IsOnAsync(DbTransaction transaction, CancellationToken cancellationToken) => EnabledAsync(transaction, cancellationToken);

    public async Task<IReadOnlyList<string>> PostDespatchAsync(Despatch despatch, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (!await EnabledAsync(transaction, cancellationToken))
        {
            return [];
        }

        var posting = new StockPosting(
            StockSources.Despatch,
            despatch.Id,
            despatch.DocumentNumber,
            StockMovementKind.Sale,
            StockDirection.Out,
            DateTime.SpecifyKind(despatch.DespatchDate, DateTimeKind.Utc),
            despatch.Lines.Where(l => l.ProductId.HasValue).Select(l => new StockPostingLine(l.ProductId!.Value, l.UnitCode, l.Quantity)).ToList()
        );
        return (await _stock!.PostAsync(transaction, posting, cancellationToken)).Warnings;
    }

    /// <summary>
    /// Undoes what the invoice posted. This looks up the invoice's own movements, so an invoice that moved nothing (it billed despatches,
    /// or the setting was off then) undoes nothing, whatever the setting says now.
    /// </summary>
    public async Task ReverseInvoiceAsync(Invoice invoice, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (_stock is null)
        {
            return;
        }

        await _stock.ReverseAsync(transaction, StockSources.Invoice, invoice.Id, StockSources.InvoiceCancellation,
            invoice.DocumentNumber, DateTime.UtcNow, cancellationToken);
    }

    private async Task<bool> EnabledAsync(DbTransaction transaction, CancellationToken cancellationToken) =>
        _stock is not null && (_settings is null || await _settings.StockFollowsDocumentsAsync(transaction, cancellationToken));
}

/// <summary>The source types stock movements carry; they match the inventory module's.</summary>
public static class StockSources
{
    public const string Invoice = "Invoice";
    public const string InvoiceCancellation = "InvoiceCancellation";
    public const string Despatch = "Despatch";
}
