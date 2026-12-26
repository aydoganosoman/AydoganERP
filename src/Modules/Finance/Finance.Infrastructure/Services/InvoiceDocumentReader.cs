using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Finance.Contracts.Enums;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Services;

public class InvoiceDocumentReader : IInvoiceDocumentReader
{
    private readonly FinanceDbContext _db;

    public InvoiceDocumentReader(FinanceDbContext db)
    {
        _db = db;
    }

    public async Task<InvoiceDocument?> GetIssuedEDocumentAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var invoice = await _db.Invoices.AsNoTracking()
                .Include(i => i.Lines)
                .FirstOrDefaultAsync(i => i.Id == invoiceId
                    && i.InvoiceType == InvoiceType.Outgoing
                    && i.Status == InvoiceStatus.Issued
                    && i.DocumentType != EDocumentType.None, cancellationToken);

            return invoice is { DocumentNumber: not null, Ettn: not null, Scenario: not null } ? ToDocument(invoice) : null;
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    public async Task MarkCancelledAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId
                    && i.InvoiceType == InvoiceType.Outgoing
                    && i.DocumentType != EDocumentType.None
                    && i.Status != InvoiceStatus.Draft, cancellationToken)
                ?? throw new InvalidOperationException($"Invoice {invoiceId} is not an issued e-document of this company.");

            if (invoice.Status != InvoiceStatus.Cancelled)
            {
                invoice.MarkCancelledAtGib();
                await DespatchInvoiceLinks.ReleaseAsync(_db, invoice.Id, cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
            }

            if (ownTransaction is not null)
            {
                await ownTransaction.CommitAsync(cancellationToken);
            }
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    /// <summary>GİB has every export invoice addressed to this account of the customs administration.</summary>
    private static readonly InvoiceDocumentParty CustomsAdministration = new("1460415308",
        "Gümrük ve Ticaret Bakanlığı Gümrükler Genel Müdürlüğü - Bilgi İşlem Dairesi Başkanlığı", "Ulus", "Türkiye",
        "Ankara", "Çankaya", "Dumlupınar Bulvarı No:151", null, null, "urn:mail:ihracatpk@gtb.gov.tr");

    private static InvoiceDocument ToDocument(Invoice invoice)
    {
        var party = invoice.Party;
        var buyer = new InvoiceDocumentParty(party.TaxNumber ?? "", party.Name ?? "", party.TaxOffice,
            party.Country ?? "Türkiye", party.City ?? "", party.District ?? "", party.AddressLine, party.Email,
            party.Phone, party.PkAlias);

        var lines = invoice.Lines.OrderBy(l => l.LineNumber)
            .Select(l => new InvoiceDocumentLine(l.LineNumber, l.ProductCode, l.Description, l.UnitCode, l.Quantity,
                l.UnitPrice, l.DiscountRate, l.GrossAmount, l.DiscountAmount, l.NetAmount, l.VatRate, l.VatAmount,
                l.VatExemptionCode, l.VatExemptionReason, l.WithholdingCode, l.WithholdingRate, l.WithholdingAmount,
                l.LineTotal, l.InvoiceDiscountShare, l.Note, l.CustomsCode, l.Barcode))
            .ToList();

        var export = invoice.IsExport
            ? new InvoiceDocumentExport(buyer, invoice.IncotermsCode ?? "", invoice.TransportModeCode ?? "")
            : null;
        if (export is not null)
        {
            buyer = CustomsAdministration;
        }

        return new InvoiceDocument(invoice.Id, invoice.DocumentNumber!, invoice.Ettn!.Value,
            (EDocumentKind)(int)invoice.DocumentType, (DocumentScenario)(int)invoice.Scenario!.Value,
            (DocumentInvoiceKind)(int)invoice.Kind, invoice.InvoiceDate, invoice.Currency,
            invoice.ExchangeRate, buyer, invoice.Notes, invoice.ReturnInvoiceNumber, invoice.ReturnInvoiceDate,
            invoice.SubTotal, invoice.DiscountTotal, invoice.VatTotal, invoice.WithholdingTotal, invoice.Total,
            invoice.PayableTotal, lines, invoice.PaymentIban, invoice.RoundingAmount, invoice.IssueTime,
            invoice.ReplacesDespatch, invoice.PaymentMeansCode, invoice.PaymentDueDate, invoice.PaymentNote,
            invoice.DespatchReferences.Select(r => new InvoiceDocumentReference(r.Number, r.Date)).ToList(),
            invoice is { OrderNumber: { } order, OrderDate: { } orderDate }
                ? new InvoiceDocumentReference(order, orderDate)
                : null,
            export,
            invoice.BranchId);
    }
}
