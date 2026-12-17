using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Models;
using Finance.Domain.Entities;
using FluentValidation;

namespace Finance.Application.Invoices;

public record CreateInvoiceCommand(
    InvoiceType InvoiceType,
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
    string? PaymentIban = null,
    decimal? InvoiceDiscountRate = null,
    decimal? InvoiceDiscountAmount = null,
    decimal RoundingAmount = 0,
    TimeOnly? IssueTime = null,
    bool ReplacesDespatch = false,
    Guid? DocumentSeriesId = null,
    string? PaymentMeansCode = null,
    DateTime? PaymentDueDate = null,
    string? PaymentNote = null,
    IReadOnlyList<DocumentReferenceInput>? DespatchReferences = null,
    string? OrderNumber = null,
    DateTime? OrderDate = null)
    : IRequest<InvoiceDto>, IFinanceRequest, IInvoiceInput;

public class CreateInvoiceValidator : InvoiceInputValidator<CreateInvoiceCommand>
{
    public CreateInvoiceValidator()
    {
        RuleFor(c => c.InvoiceType).IsInEnum();
    }
}

public class CreateInvoiceHandler : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public CreateInvoiceHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = Invoice.Create(request.InvoiceType, request.ToHeader());
        invoice.ReplaceLines(request.ToLines());

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }
}
