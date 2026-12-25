using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Common;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Commands.CompleteStockDocument;

public class CompleteStockDocumentCommandHandler(IInventoryDbContext db, IStockSettings settings)
    : ICommandHandler<CompleteStockDocumentCommand, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(CompleteStockDocumentCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.SourceId, cancellationToken);
        var document = await db.StockDocuments.FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (document is null)
        {
            return StockDocumentDto.Pending;
        }

        if (document.Status is StockDocumentStatus.Cancelled or StockDocumentStatus.CoveredByDespatches)
        {
            return StockDocumentDto.From(document);
        }

        if (!await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken))
        {
            return StockDocumentDto.From(document, enabled: false);
        }

        document.Posted(await StockPoster.PostAsync(db, document, settings, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        return await StockDocumentDto.OfAsync(db, document, cancellationToken);
    }
}
