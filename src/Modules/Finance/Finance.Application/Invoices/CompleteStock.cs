using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Despatches;
using Finance.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Invoices;

/// <summary>What completing a document's stock found: whether the company's setting was on, and what still needs a look.</summary>
public record StockCompletionDto(bool Enabled, IReadOnlyList<string> Warnings);

/// <summary>
/// Posts the stock of an issued invoice that has none yet, or only some of its products: after a unit was added to a product card,
/// or after the company turned the setting on. Products the document has already moved are left as they are.
/// </summary>
public record CompleteInvoiceStockCommand(Guid Id) : IRequest<StockCompletionDto>, IFinanceRequest;

public class CompleteInvoiceStockHandler : IRequestHandler<CompleteInvoiceStockCommand, StockCompletionDto>
{
    private readonly IFinanceDbContext _db;
    private readonly DocumentStock _stock;

    public CompleteInvoiceStockHandler(IFinanceDbContext db, DocumentStock stock)
    {
        _db = db;
        _stock = stock;
    }

    public async Task<StockCompletionDto> Handle(CompleteInvoiceStockCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices.AsNoTracking().Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);
        if (invoice.Status != InvoiceStatus.Issued)
        {
            throw new ValidationException(new[] { new ValidationFailure(nameof(Invoice), "Stok hareketi yalnızca kesilmiş faturada tamamlanır.") });
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Completing stock must run inside the request transaction.");
        if (!await _stock.IsOnAsync(transaction, cancellationToken))
        {
            return new StockCompletionDto(false, []);
        }

        var billsDespatches = await _db.Despatches.AnyAsync(d => d.InvoiceId == invoice.Id, cancellationToken);
        return new StockCompletionDto(true, await _stock.PostInvoiceAsync(invoice, billsDespatches, transaction, cancellationToken));
    }
}

public record CompleteDespatchStockCommand(Guid Id) : IRequest<StockCompletionDto>, IFinanceRequest;

public class CompleteDespatchStockHandler : IRequestHandler<CompleteDespatchStockCommand, StockCompletionDto>
{
    private readonly IFinanceDbContext _db;
    private readonly DocumentStock _stock;

    public CompleteDespatchStockHandler(IFinanceDbContext db, DocumentStock stock)
    {
        _db = db;
        _stock = stock;
    }

    public async Task<StockCompletionDto> Handle(CompleteDespatchStockCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        if (despatch.Status != DespatchStatus.Issued)
        {
            throw new ValidationException(new[] { new ValidationFailure(nameof(Despatch), "Stok hareketi yalnızca kesilmiş irsaliyede tamamlanır.") });
        }

        var transaction = _db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Completing stock must run inside the request transaction.");
        if (!await _stock.IsOnAsync(transaction, cancellationToken))
        {
            return new StockCompletionDto(false, []);
        }

        return new StockCompletionDto(true, await _stock.PostDespatchAsync(despatch, transaction, cancellationToken));
    }
}
