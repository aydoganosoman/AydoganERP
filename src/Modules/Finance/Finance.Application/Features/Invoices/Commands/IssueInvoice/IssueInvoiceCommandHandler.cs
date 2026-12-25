using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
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

        var number = invoice.InvoiceType == InvoiceType.Outgoing
            ? await AllocateAsync(invoice, cancellationToken)
            : request.DocumentNumber ?? throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(request.DocumentNumber), "Gelen faturada tedarikçinin belge numarası gerekli.")
            });

        // Despatches billed on this invoice moved the goods when they were issued; the event says so.
        var billsDespatches = await _db.Despatches.AnyAsync(d => d.InvoiceId == invoice.Id, cancellationToken);
        invoice.Issue(number, billsDespatches);
        await CustomerLedgerPoster.PostInvoiceIssuedAsync(_db, invoice, cancellationToken);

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
        return _numbers.AllocateAsync(documentType, year, transaction, invoice.DocumentSeriesId, cancellationToken);
    }
}
