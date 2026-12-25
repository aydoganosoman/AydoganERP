using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Shared.Contracts;

namespace Finance.Application.Features.Despatches.Commands.UpdateDespatch;

public class UpdateDespatchCommandHandler : ICommandHandler<UpdateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly IWarehouseDirectory? _warehouses;

    public UpdateDespatchCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IClassificationDirectory> directory,
        IEnumerable<IWarehouseDirectory> warehouses)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _warehouses = warehouses.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(UpdateDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        var lines = request.ToLines().ToList();
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        despatch.UpdateHeader(request.ToHeader());
        despatch.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
