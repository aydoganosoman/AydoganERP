using System.Globalization;
using BuildingBlocks.Domain.Common;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Services;

/// <summary>
/// Records a received e-invoice as an incoming invoice. It is issued under the seller's number when the invoice's
/// own calculation comes to the seller's totals and every line is a product or is said to have none; otherwise it
/// stays a draft for someone to look at.
/// </summary>
public class PurchaseInvoiceImporter : IPurchaseInvoiceImporter
{
    private readonly FinanceDbContext _db;
    private readonly IWarehouseDirectory? _warehouses;

    public PurchaseInvoiceImporter(FinanceDbContext db, IEnumerable<IWarehouseDirectory>? warehouses = null)
    {
        _db = db;
        _warehouses = warehouses?.FirstOrDefault();
    }

    public Task<IReadOnlyList<PurchaseLineChoice>> MatchAsync(PurchaseInvoiceDraft draft,
        CancellationToken cancellationToken = default) =>
        InTransactionAsync<IReadOnlyList<PurchaseLineChoice>>(async () =>
        {
            var known = await SupplierProducts.LoadAsync(_db, draft.Seller.TaxNumber?.Trim(), cancellationToken);
            return draft.Lines.Select((line, index) =>
                    known.TryGetValue(SupplierProduct.KeyOf(line.ProductCode, line.Description), out var productId)
                        ? new PurchaseLineChoice(index + 1, productId, productId is null)
                        : null)
                .OfType<PurchaseLineChoice>()
                .ToList();
        }, cancellationToken);

    public Task<PurchaseInvoiceImportResult> ImportAsync(PurchaseInvoiceDraft draft, Guid? customerId = null,
        IReadOnlyList<PurchaseLineChoice>? choices = null, CancellationToken cancellationToken = default,
        Guid? warehouseId = null) =>
        // Recorded before (the e-invoice side may have failed to note it): hand back the same invoice.
        InTransactionAsync(async () => await ExistingAsync(draft.Ettn, cancellationToken)
            ?? await AddAsync(draft, customerId, choices ?? [], warehouseId, cancellationToken), cancellationToken);

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        // RLS only lets rows in inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var result = await work();
            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(cancellationToken);
            }

            return result;
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    private async Task<PurchaseInvoiceImportResult?> ExistingAsync(Guid ettn, CancellationToken cancellationToken)
    {
        var existing = await _db.Invoices.AsNoTracking()
            .Where(i => i.InvoiceType == InvoiceType.Incoming && i.Ettn == ettn)
            .Select(i => new { i.Id, i.Status })
            .FirstOrDefaultAsync(cancellationToken);
        return existing is null
            ? null
            : new PurchaseInvoiceImportResult(existing.Id, existing.Status == InvoiceStatus.Issued, []);
    }

    private async Task<PurchaseInvoiceImportResult> AddAsync(PurchaseInvoiceDraft draft, Guid? customerId,
        IReadOnlyList<PurchaseLineChoice> choices, Guid? warehouseId, CancellationToken cancellationToken)
    {
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, warehouseId, [], cancellationToken);
        var invoice = Invoice.Create(InvoiceType.Incoming, Header(draft) with { CustomerId = customerId, WarehouseId = warehouseId });
        invoice.RecordReceivedEttn(draft.Ettn);
        var seller = invoice.Party.TaxNumber;
        var known = await SupplierProducts.LoadAsync(_db, seller, cancellationToken);
        var chosen = choices.GroupBy(c => c.LineNumber).ToDictionary(g => g.Key, g => g.Last());
        var links = new List<(string Key, Guid? ProductId)>();
        var products = new List<Guid?>();
        var cleared = new List<string>();
        var unmatched = 0;
        foreach (var (line, index) in draft.Lines.Select((l, i) => (l, i)))
        {
            var key = SupplierProduct.KeyOf(line.ProductCode, line.Description);
            Guid? productId = null;
            if (chosen.TryGetValue(index + 1, out var choice))
            {
                // A choice with neither takes back what was remembered: the user cleared it.
                if (choice.NoProduct || choice.ProductId is not null)
                {
                    productId = choice.NoProduct ? null : choice.ProductId;
                    links.Add((key, productId));
                }
                else
                {
                    cleared.Add(key);
                    unmatched++;
                }
            }
            else if (!known.TryGetValue(key, out productId))
            {
                unmatched++;
            }

            products.Add(productId);
        }

        invoice.ReplaceLines(draft.Lines.Select((l, i) => new InvoiceLineData(products[i], l.Description, l.Quantity, l.UnitPrice,
            l.VatRate, l.ProductCode, l.UnitCode, l.DiscountRate, l.VatExemptionCode, l.VatExemptionReason,
            l.WithholdingCode, l.WithholdingRate)));

        var problems = invoice.GetIssueProblems().ToList();
        if (unmatched > 0)
        {
            problems.Add($"{unmatched} kalem bir ürünle eşleştirilmedi; taslakta ürününü seçip faturayı işleyin.");
        }

        if (invoice.VatTotal != draft.VatTotal || invoice.PayableTotal != draft.PayableTotal)
        {
            problems.Add(string.Format(CultureInfo.InvariantCulture,
                "Kalemler {0:0.00} ödenecek tutar ve {1:0.00} KDV ediyor; satıcının faturası ise {2:0.00} ve {3:0.00} KDV.",
                invoice.PayableTotal, invoice.VatTotal, draft.PayableTotal, draft.VatTotal));
        }

        // Two sellers can print the same number; one seller cannot.
        var number = draft.DocumentNumber.Trim();
        if (await _db.Invoices.AnyAsync(i => i.InvoiceType == InvoiceType.Incoming && i.DocumentNumber == number
                && i.Party.TaxNumber == seller, cancellationToken))
        {
            problems.Add($"Bu satıcıdan {number} numarasıyla kayıtlı bir alış faturası zaten var.");
        }

        if (problems.Count == 0)
        {
            invoice.Issue(number);
            await CustomerLedgerPoster.PostInvoiceIssuedAsync(_db, invoice, cancellationToken);
        }

        _db.Invoices.Add(invoice);
        await SupplierProducts.ForgetAsync(_db, seller, cleared.Except(links.Select(l => l.Key)).ToList(), cancellationToken);
        await SupplierProducts.RememberAsync(_db, seller, links, cancellationToken);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request recorded it at the same moment.
            throw new DomainException("Bu fatura şu anda alış faturası olarak kaydediliyor; görmek için sayfayı yenileyin.");
        }

        return new PurchaseInvoiceImportResult(invoice.Id, problems.Count == 0, problems);
    }

    private static InvoiceHeader Header(PurchaseInvoiceDraft draft)
    {
        if (!CurrencyCodes.IsValid(draft.CurrencyCode))
        {
            throw new DomainException($"{draft.CurrencyCode} geçerli bir ISO 4217 para birimi değil.");
        }

        var currency = CurrencyCodes.Normalize(draft.CurrencyCode);

        var seller = draft.Seller;
        var party = new InvoiceParty(seller.TaxNumber, seller.Name, seller.TaxOffice, seller.Country, seller.City,
            seller.District, seller.AddressLine, seller.Email, seller.Phone, null);
        var source = $"Gelen e-belge {draft.DocumentNumber}, ETTN {draft.Ettn}";
        var notes = string.IsNullOrWhiteSpace(draft.Notes) ? source : $"{source}\n{draft.Notes.Trim()}";

        return new InvoiceHeader(draft.IssueDateUtc, null, party, (EDocumentType)(int)draft.DocumentKind,
            draft.Scenario is { } scenario ? (InvoiceScenario)(int)scenario : null, (InvoiceKind)(int)draft.Kind, currency,
            CurrencyCodes.IsLocal(currency) ? 1 : draft.ExchangeRate, null, notes.Length > 2000 ? notes[..2000] : notes,
            draft.ReturnInvoiceNumber, draft.ReturnInvoiceDate);
    }
}
