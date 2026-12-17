using System.Globalization;
using BuildingBlocks.Domain.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Finance.Infrastructure.Services;

/// <summary>
/// Records a received e-invoice as an incoming invoice. It is issued under the seller's number when the invoice's
/// own calculation comes to the seller's totals; otherwise it stays a draft for someone to look at.
/// </summary>
public class PurchaseInvoiceImporter : IPurchaseInvoiceImporter
{
    private readonly FinanceDbContext _db;

    public PurchaseInvoiceImporter(FinanceDbContext db) => _db = db;

    public async Task<PurchaseInvoiceImportResult> ImportAsync(PurchaseInvoiceDraft draft, CancellationToken cancellationToken = default)
    {
        // RLS only lets rows in inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            // Recorded before (the e-invoice side may have failed to note it): hand back the same invoice.
            var result = await ExistingAsync(draft.Ettn, cancellationToken) ?? await AddAsync(draft, cancellationToken);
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

    private async Task<PurchaseInvoiceImportResult> AddAsync(PurchaseInvoiceDraft draft, CancellationToken cancellationToken)
    {
        var invoice = Invoice.Create(InvoiceType.Incoming, Header(draft));
        invoice.RecordReceivedEttn(draft.Ettn);
        invoice.ReplaceLines(draft.Lines.Select(l => new InvoiceLineData(null, l.Description, l.Quantity, l.UnitPrice,
            l.VatRate, l.ProductCode, l.UnitCode, l.DiscountRate, l.VatExemptionCode, l.VatExemptionReason,
            l.WithholdingCode, l.WithholdingRate)));

        var problems = invoice.GetIssueProblems().ToList();
        if (invoice.VatTotal != draft.VatTotal || invoice.PayableTotal != draft.PayableTotal)
        {
            problems.Add(string.Format(CultureInfo.InvariantCulture,
                "The lines come to {0:0.00} payable with {1:0.00} VAT, the seller's invoice to {2:0.00} with {3:0.00}.",
                invoice.PayableTotal, invoice.VatTotal, draft.PayableTotal, draft.VatTotal));
        }

        // Two sellers can print the same number; one seller cannot.
        var number = draft.DocumentNumber.Trim();
        var seller = invoice.Party.TaxNumber;
        if (await _db.Invoices.AnyAsync(i => i.InvoiceType == InvoiceType.Incoming && i.DocumentNumber == number
                && i.Party.TaxNumber == seller, cancellationToken))
        {
            problems.Add($"A purchase invoice from this seller is already recorded under the number {number}.");
        }

        if (problems.Count == 0)
        {
            invoice.Issue(number);
        }

        _db.Invoices.Add(invoice);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Another request recorded it at the same moment.
            throw new DomainException("This invoice is being recorded as a purchase already; refresh to see it.");
        }

        return new PurchaseInvoiceImportResult(invoice.Id, problems.Count == 0, problems);
    }

    private static InvoiceHeader Header(PurchaseInvoiceDraft draft)
    {
        if (!Enum.TryParse<CurrencyCode>(draft.CurrencyCode, ignoreCase: true, out var currency) || !Enum.IsDefined(currency))
        {
            throw new DomainException($"The currency {draft.CurrencyCode} is not supported.");
        }

        var seller = draft.Seller;
        var party = new InvoiceParty(seller.TaxNumber, seller.Name, seller.TaxOffice, seller.Country, seller.City,
            seller.District, seller.AddressLine, seller.Email, seller.Phone, null);
        var source = $"Gelen e-belge {draft.DocumentNumber}, ETTN {draft.Ettn}";
        var notes = string.IsNullOrWhiteSpace(draft.Notes) ? source : $"{source}\n{draft.Notes.Trim()}";

        return new InvoiceHeader(draft.IssueDateUtc, null, party, (EDocumentType)(int)draft.DocumentKind,
            draft.Scenario is { } scenario ? (InvoiceScenario)(int)scenario : null, (InvoiceKind)(int)draft.Kind, currency,
            currency == CurrencyCode.Try ? 1 : draft.ExchangeRate, null, notes.Length > 2000 ? notes[..2000] : notes,
            draft.ReturnInvoiceNumber, draft.ReturnInvoiceDate);
    }
}
