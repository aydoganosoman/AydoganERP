using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Classification;
using Finance.Application.Models;
using Finance.Domain.Entities;
using FluentValidation;
using Shared.Contracts;
using SystemReference.Contracts;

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
    DateTime? OrderDate = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    string? IncotermsCode = null,
    string? TransportModeCode = null)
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
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;

    public CreateInvoiceHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory, ITaxCodeDirectory taxCodes)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _taxCodes = taxCodes;
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var problem = await _taxCodes.FindProblemAsync(
            request.ToLines().Select(l => l.VatExemptionCode), request.ToLines().Select(l => l.WithholdingCode), cancellationToken);
        Guard.Against(problem is not null, problem!);

        var invoice = Invoice.Create(request.InvoiceType, request.ToHeader());
        invoice.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }
}
