using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Common;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Features.Invoices.Commands.IssueInvoice;

public class IssueInvoiceCommandHandler : ICommandHandler<IssueInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;

    public IssueInvoiceCommandHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<InvoiceDto> Handle(IssueInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        // Check the rules before taking a number, so a rejected invoice does not hold one.
        var problems = invoice.Status == InvoiceStatus.Draft ? invoice.GetIssueProblems() : [];
        if (problems.Count > 0)
        {
            throw new ValidationException(problems.Select(p => new ValidationFailure(nameof(Invoice), p)));
        }

        var manualNumber = !string.IsNullOrWhiteSpace(request.DocumentNumber)
            ? request.DocumentNumber.Trim()
            : (!string.IsNullOrWhiteSpace(invoice.DocumentNumber) ? invoice.DocumentNumber.Trim() : null);

        string number;
        if (invoice.InvoiceType == InvoiceType.Incoming)
        {
            number = manualNumber ?? throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(request.DocumentNumber), "Gelen faturada tedarikçinin belge numarası gerekli.")
            });
        }
        else if (!invoice.IsEDocument)
        {
            number = manualNumber ?? throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(request.DocumentNumber), "Manuel (e-belge dışı) faturada belge numarası gerekli.")
            });
        }
        else
        {
            number = manualNumber ?? await AllocateAsync(invoice, cancellationToken);
        }

        if (invoice.InvoiceType == InvoiceType.Outgoing)
        {
            var duplicate = await _db.Invoices.AsNoTracking()
                .AnyAsync(i => i.Id != invoice.Id && i.InvoiceType == InvoiceType.Outgoing && i.DocumentNumber == number, cancellationToken);
            Guard.Against(duplicate, $"'{number}' numaralı giden fatura zaten mevcut.");
        }

        // Despatches or commercial receipts billed on this invoice moved the goods when posted; the event says so.
        var billsDespatches = await _db.Despatches.AnyAsync(d => d.InvoiceId == invoice.Id, cancellationToken);
        var convertedReceipts = await _db.CommercialReceipts
            .Include(r => r.Payments)
            .Where(r => r.ConvertedInvoiceId == invoice.Id)
            .ToListAsync(cancellationToken);

        invoice.Issue(number, billsDespatches || convertedReceipts.Count > 0);
        if (convertedReceipts.Count > 0)
        {
            await CustomerLedgerPoster.PostCommercialReceiptsConvertedAsync(_db, invoice, convertedReceipts, cancellationToken);
        }

        await CustomerLedgerPoster.PostInvoiceIssuedAsync(_db, invoice, cancellationToken);

        if (convertedReceipts.Count > 0 && invoice.CustomerId is not null)
        {
            await CarryOverReceiptAllocationsAsync(invoice, convertedReceipts, cancellationToken);
        }

        // Products linked on a received invoice's draft are remembered for the supplier's next one.
        if (invoice.InvoiceType == InvoiceType.Incoming && invoice.Ettn is not null)
        {
            await SupplierProducts.RememberAsync(_db, invoice.Party.TaxNumber,
                invoice.Lines.Where(l => l.ProductId is not null)
                    .Select(l => (SupplierProduct.KeyOf(l.ProductCode, l.Description), l.ProductId)),
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }

    private Task<string> AllocateAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var documentType = InvoiceNumbering.SeriesType(invoice.DocumentType)
            ?? throw new InvalidOperationException("Only e-documents take a series number.");

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Issuing must run inside the request transaction.");
        var year = TurkeyTime.FromUtc(invoice.InvoiceDate).Year;
        return _numbers.AllocateAsync(documentType, year, transaction, invoice.DocumentSeriesId, invoice.BranchId, cancellationToken);
    }

    private async Task CarryOverReceiptAllocationsAsync(
        Invoice invoice,
        IReadOnlyList<CommercialReceipt> convertedReceipts,
        CancellationToken cancellationToken)
    {
        var txIds = convertedReceipts
            .Where(r => r.CustomerId == invoice.CustomerId)
            .SelectMany(r => r.Payments)
            .Select(p => p.TransactionId)
            .Distinct()
            .ToList();

        if (txIds.Count == 0 || invoice.RemainingAmount <= 0m)
        {
            return;
        }

        var expectedTxType = invoice.InvoiceType == InvoiceType.Outgoing
            ? FinancialTransactionType.Collection
            : FinancialTransactionType.Payment;

        var transactions = await _db.FinancialTransactions
            .Where(t => txIds.Contains(t.Id)
                && !t.IsReversed
                && t.TransactionType == expectedTxType
                && t.CustomerId == invoice.CustomerId
                && t.Currency == invoice.Currency)
            .OrderBy(t => t.TransactionDate)
            .ToListAsync(cancellationToken);

        var allocatedByTx = await _db.PaymentAllocations
            .AsNoTracking()
            .Where(a => txIds.Contains(a.TransactionId))
            .GroupBy(a => a.TransactionId)
            .Select(g => new { g.Key, Total = g.Sum(a => a.AllocatedAmount) })
            .ToDictionaryAsync(x => x.Key, x => x.Total, cancellationToken);

        foreach (var tx in transactions)
        {
            if (invoice.RemainingAmount <= 0m)
            {
                break;
            }

            var available = tx.Amount - allocatedByTx.GetValueOrDefault(tx.Id, 0m);
            var toAllocate = Math.Min(available, invoice.RemainingAmount);
            if (toAllocate <= 0m)
            {
                continue;
            }

            await PaymentAllocationService.AllocateAsync(
                _db,
                tx,
                [new AllocationItem(invoice.Id, toAllocate)],
                cancellationToken);
        }
    }
}
