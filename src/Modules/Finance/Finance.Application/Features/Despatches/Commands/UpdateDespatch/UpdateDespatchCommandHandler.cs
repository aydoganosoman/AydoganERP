using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Shared.Contracts;

namespace Finance.Application.Features.Despatches.Commands.UpdateDespatch;

public class UpdateDespatchCommandHandler : ICommandHandler<UpdateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public UpdateDespatchCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(UpdateDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = await DespatchQueries.LoadAsync(_db, request.Id, cancellationToken);
        despatch.UpdateHeader(request.ToHeader());
        despatch.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
