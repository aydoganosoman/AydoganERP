using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Classification;
using Finance.Application.Models;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using SystemReference.Contracts;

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

public class UpdateInvoiceValidator : InvoiceInputValidator<UpdateInvoiceCommand>;

public class UpdateInvoiceHandler : IRequestHandler<UpdateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;

    public UpdateInvoiceHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory, ITaxCodeDirectory taxCodes)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _taxCodes = taxCodes;
    }

    public async Task<InvoiceDto> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        var problem = await _taxCodes.FindProblemAsync(
            request.ToLines().Select(l => l.VatExemptionCode), request.ToLines().Select(l => l.WithholdingCode), cancellationToken);
        Guard.Against(problem is not null, problem!);

        invoice.UpdateHeader(request.ToHeader());
        invoice.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);

        await _db.SaveChangesAsync(cancellationToken);
        return InvoiceDto.From(invoice);
    }
}
