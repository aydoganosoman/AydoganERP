using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Queries.GetStockDocument;

public class GetStockDocumentQueryHandler(IInventoryDbContext db, IStockSettings settings)
    : IQueryHandler<GetStockDocumentQuery, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(GetStockDocumentQuery request, CancellationToken cancellationToken)
    {
        var document = await db.StockDocuments.AsNoTracking().FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (document is not null)
        {
            return await StockDocumentDto.OfAsync(db, document, cancellationToken);
        }

        // A document issued before stock followed events has movements but no record of its own.
        if (await db.StockMovements.AsNoTracking().AnyAsync(m => m.SourceType == request.SourceType && m.SourceId == request.SourceId, cancellationToken))
        {
            return new StockDocumentDto(nameof(StockDocumentStatus.Posted), []);
        }

        // With the setting off nothing is owed to stock, so there is nothing to wait for.
        return StockDocumentDto.Pending with { Enabled = await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken) };
    }
}
