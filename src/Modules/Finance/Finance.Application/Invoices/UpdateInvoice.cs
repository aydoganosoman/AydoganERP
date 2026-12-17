using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Invoices;

/// <summary>Replaces the header and all lines of a draft. The direction cannot change.</summary>
public record UpdateInvoiceCommand(
    Guid Id,
    DateTime InvoiceDate,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    EDocumentType DocumentType = EDocumentType.None,
    InvoiceScenario? Scenario = null,
    InvoiceKind Kind = InvoiceKind.Sale,
    CurrencyCode Currency = CurrencyCode.Try,
    decimal ExchangeRate = 1,
    DateTime? DueDate = null,
    string? Notes = null,
    string? ReturnInvoiceNumber = null,
    DateTime? ReturnInvoiceDate = null,
    IReadOnlyList<InvoiceLineItem>? Lines = null,
    string? PaymentIban = null)
    : IRequest<InvoiceDto>, IFinanceRequest, IInvoiceInput;

public class UpdateInvoiceValidator : InvoiceInputValidator<UpdateInvoiceCommand>;

public class UpdateInvoiceHandler : IRequestHandler<UpdateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public UpdateInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        invoice.UpdateHeader(request.ToHeader());
        invoice.ReplaceLines(request.ToLines());

        await _db.SaveChangesAsync(cancellationToken);
        return InvoiceDto.From(invoice);
    }
}
