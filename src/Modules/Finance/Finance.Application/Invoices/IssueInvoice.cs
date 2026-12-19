using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Invoices;

/// <summary>
/// Outgoing invoices take the next number of the company's series for their document type.
/// Incoming invoices keep the supplier's number, which the caller must give.
/// </summary>
public record IssueInvoiceCommand(Guid Id, string? DocumentNumber = null) : IRequest<InvoiceDto>, IFinanceRequest;

public class IssueInvoiceValidator : AbstractValidator<IssueInvoiceCommand>
{
    public IssueInvoiceValidator()
    {
        RuleFor(c => c.DocumentNumber).MaximumLength(50);
    }
}

public class IssueInvoiceHandler : IRequestHandler<IssueInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;
    private readonly DocumentStock _stock;

    public IssueInvoiceHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers, DocumentStock stock)
    {
        _db = db;
        _numbers = numbers;
        _stock = stock;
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

        invoice.Issue(number);
        await _db.SaveChangesAsync(cancellationToken);

        // Despatches billed on this invoice moved the stock when they were issued; the invoice must not take it out again.
        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Issuing must run inside the request transaction.");
        var billsDespatches = await _db.Despatches.AnyAsync(d => d.InvoiceId == invoice.Id, cancellationToken);
        var warnings = await _stock.PostInvoiceAsync(invoice, billsDespatches, transaction, cancellationToken);
        return InvoiceDto.From(invoice) with { StockWarnings = warnings };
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

internal static class InvoiceNumbering
{
    /// <summary>The series type an outgoing invoice is numbered from; paper invoices take none.</summary>
    public static DocumentType? SeriesType(EDocumentType documentType) => documentType switch
    {
        EDocumentType.EInvoice => DocumentType.EInvoice,
        EDocumentType.EArchive => DocumentType.EArchive,
        _ => null
    };
}

/// <summary>
/// The number an outgoing invoice of this type would take from the series if issued now, for the form to show.
/// Nothing is taken: an invoice issued in between takes it first.
/// </summary>
public record GetNextInvoiceNumberQuery(
    InvoiceType InvoiceType,
    EDocumentType DocumentType,
    Guid? SeriesId = null,
    DateTime? InvoiceDate = null) : IRequest<NextInvoiceNumberDto>, IFinanceRequest;

public class GetNextInvoiceNumberHandler : IRequestHandler<GetNextInvoiceNumberQuery, NextInvoiceNumberDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IDocumentNumberAllocator _numbers;

    public GetNextInvoiceNumberHandler(IFinanceDbContext db, IDocumentNumberAllocator numbers)
    {
        _db = db;
        _numbers = numbers;
    }

    public async Task<NextInvoiceNumberDto> Handle(GetNextInvoiceNumberQuery request, CancellationToken cancellationToken)
    {
        if (request.InvoiceType != InvoiceType.Outgoing || InvoiceNumbering.SeriesType(request.DocumentType) is not { } type)
        {
            return new NextInvoiceNumberDto(null);
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("The query must run inside the request transaction.");
        var date = request.InvoiceDate ?? DateTime.UtcNow;
        var year = (date.Kind == DateTimeKind.Utc ? TurkeyTime.FromUtc(date) : date).Year;
        return new NextInvoiceNumberDto(await _numbers.PeekAsync(type, year, transaction, request.SeriesId, cancellationToken));
    }
}

public record CancelInvoiceCommand(Guid Id) : IRequest<bool>, IFinanceRequest;

public class CancelInvoiceHandler : IRequestHandler<CancelInvoiceCommand, bool>
{
    private readonly IFinanceDbContext _db;
    private readonly DocumentStock _stock;

    public CancelInvoiceHandler(IFinanceDbContext db, DocumentStock stock)
    {
        _db = db;
        _stock = stock;
    }

    public async Task<bool> Handle(CancelInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        invoice.Cancel();
        await Despatches.DespatchInvoiceLinks.ReleaseAsync(_db, invoice.Id, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Cancelling must run inside the request transaction.");
        await _stock.ReverseInvoiceAsync(invoice, transaction, cancellationToken);
        return true;
    }
}
