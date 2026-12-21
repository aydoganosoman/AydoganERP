using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Classification.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

namespace Finance.Application.Features.Classification.Commands.SetInvoiceClassification;

public class SetInvoiceClassificationCommandHandler : ICommandHandler<SetInvoiceClassificationCommand, DocumentClassificationDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public SetInvoiceClassificationCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DocumentClassificationDto> Handle(
        SetInvoiceClassificationCommand request,
        CancellationToken cancellationToken
    )
    {
        var invoice =
            await _db.Invoices.FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        invoice.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentClassificationDto(invoice.Id, invoice.CategoryId, invoice.FolderId, invoice.TagIds);
    }
}
