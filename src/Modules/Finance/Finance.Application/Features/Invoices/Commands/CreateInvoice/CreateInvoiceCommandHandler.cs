using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Shared.Contracts;
using SystemReference.Contracts;

namespace Finance.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler : ICommandHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;
    private readonly IWarehouseDirectory? _warehouses;

    public CreateInvoiceCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IClassificationDirectory> directory,
        ITaxCodeDirectory taxCodes,
        IEnumerable<IWarehouseDirectory> warehouses)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _taxCodes = taxCodes;
        _warehouses = warehouses.FirstOrDefault();
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var lines = request.ToLines().ToList();
        var problem = await _taxCodes.FindProblemAsync(
            lines.Select(l => l.VatExemptionCode), lines.Select(l => l.WithholdingCode), cancellationToken);
        Guard.Against(problem is not null, problem!);
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        var invoice = Invoice.Create(request.InvoiceType, request.ToHeader());
        invoice.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        return InvoiceDto.From(invoice);
    }
}
