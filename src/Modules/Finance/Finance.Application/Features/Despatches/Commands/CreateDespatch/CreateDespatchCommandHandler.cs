using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Shared.Contracts;

namespace Finance.Application.Features.Despatches.Commands.CreateDespatch;

public class CreateDespatchCommandHandler : ICommandHandler<CreateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;
    private readonly IWarehouseDirectory? _warehouses;

    public CreateDespatchCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IClassificationDirectory> directory,
        IEnumerable<IWarehouseDirectory> warehouses)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
        _warehouses = warehouses.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(CreateDespatchCommand request, CancellationToken cancellationToken)
    {
        var lines = request.ToLines().ToList();
        await DocumentWarehouses.EnsureKnownActiveAsync(_warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);

        var despatch = Despatch.Create(request.ToHeader());
        despatch.ReplaceLines(lines);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        _db.Despatches.Add(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
