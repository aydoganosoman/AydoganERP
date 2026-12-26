using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockDocuments.Common;
using Inventory.Application.Features.StockDocuments.Dtos;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Domain.Enums;

namespace Inventory.Application.Features.StockDocuments.Commands.ApplyStockDocument;

public class ApplyStockDocumentCommandHandler(IInventoryDbContext db, IStockSettings settings)
    : ICommandHandler<ApplyStockDocumentCommand, StockDocumentDto>
{
    public async Task<StockDocumentDto> Handle(ApplyStockDocumentCommand request, CancellationToken cancellationToken)
    {
        await db.LockDocumentAsync(request.SourceId, cancellationToken);
        var existing = await db.StockDocuments.FirstOrDefaultAsync(
            d => d.SourceType == request.SourceType && d.SourceId == request.SourceId, cancellationToken);
        if (existing is not null)
        {
            return StockDocumentDto.From(existing); // Delivered before, or cancelled before it got here.
        }

        var status = request.CoveredByDespatches ? StockDocumentStatus.CoveredByDespatches
            : await settings.StockFollowsDocumentsAsync(db.CurrentDbTransaction!, cancellationToken) ? StockDocumentStatus.Posted
            : StockDocumentStatus.SettingOff;
        var document = new StockDocument(request.SourceType, request.SourceId, request.Reference, status, request.MovementType,
            request.MovedAt, request.Lines, request.DefaultWarehouseId);
        if (db.CurrentBranchId.HasValue)
        {
            document.BranchId = db.CurrentBranchId.Value;
        }
        db.StockDocuments.Add(document);

        if (status == StockDocumentStatus.Posted)
        {
            document.Posted(await StockPoster.PostAsync(db, document, settings, cancellationToken));
        }

        await db.SaveChangesAsync(cancellationToken);
        return StockDocumentDto.From(document);
    }
}
