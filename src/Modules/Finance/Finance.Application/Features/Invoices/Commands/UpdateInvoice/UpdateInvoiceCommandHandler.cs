using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using SystemReference.Contracts;

namespace Finance.Application.Features.Invoices.Commands.UpdateInvoice;

public class UpdateInvoiceCommandHandler : ICommandHandler<UpdateInvoiceCommand, InvoiceDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly ITaxCodeDirectory _taxCodes;
    private readonly IWarehouseDirectory? _warehouses;

    public UpdateInvoiceCommandHandler(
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

    public async Task<InvoiceDto> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        var lines = request.ToLines().ToList();
        var problem = await _taxCodes.FindProblemAsync(
            lines.Select(l => l.VatExemptionCode), lines.Select(l => l.WithholdingCode), cancellationToken);
        Guard.Against(problem is not null, problem!);
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        invoice.UpdateHeader(request.ToHeader());
        if (invoice.InvoiceType == InvoiceType.Outgoing && invoice.DocumentNumber is not null)
        {
            var duplicate = await _db.Invoices.AsNoTracking()
                .AnyAsync(i => i.Id != invoice.Id && i.InvoiceType == InvoiceType.Outgoing && i.DocumentNumber == invoice.DocumentNumber, cancellationToken);
            Guard.Against(duplicate, $"'{invoice.DocumentNumber}' numaralı giden fatura zaten mevcut.");
        }

        invoice.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);

        await _db.SaveChangesAsync(cancellationToken);
        return InvoiceDto.From(invoice);
    }
}
