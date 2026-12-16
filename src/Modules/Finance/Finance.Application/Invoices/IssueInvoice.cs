using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Invoices;

public record IssueInvoiceCommand(Guid Id) : IRequest<InvoiceDto>, IFinanceRequest;

public class IssueInvoiceHandler : IRequestHandler<IssueInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public IssueInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(IssueInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        var documentNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        invoice.Issue(documentNumber);

        await _db.SaveChangesAsync(cancellationToken);
        return InvoiceDto.From(invoice);
    }
}

public record CancelInvoiceCommand(Guid Id) : IRequest<bool>, IFinanceRequest;

public class CancelInvoiceHandler : IRequestHandler<CancelInvoiceCommand, bool>
{
    private readonly IFinanceDbContext _db;

    public CancelInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<bool> Handle(CancelInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        invoice.Cancel();
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
