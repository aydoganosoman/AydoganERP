using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Shared.Contracts;

namespace Finance.Application.Features.Despatches.Commands.CreateDespatch;

public class CreateDespatchCommandHandler : ICommandHandler<CreateDespatchCommand, DespatchDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public CreateDespatchCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DespatchDto> Handle(CreateDespatchCommand request, CancellationToken cancellationToken)
    {
        var despatch = Despatch.Create(request.ToHeader());
        despatch.ReplaceLines(request.ToLines());
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        _db.Despatches.Add(despatch);
        await _db.SaveChangesAsync(cancellationToken);
        return DespatchDto.From(despatch);
    }
}
