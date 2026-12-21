using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Shared.Contracts;
using SystemReference.Contracts;

namespace Finance.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler : ICommandHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;

    public CreateInvoiceCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory, ITaxCodeDirectory taxCodes)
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
