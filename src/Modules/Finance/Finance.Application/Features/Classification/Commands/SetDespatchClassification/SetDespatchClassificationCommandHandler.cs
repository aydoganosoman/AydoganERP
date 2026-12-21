using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Classification.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

namespace Finance.Application.Features.Classification.Commands.SetDespatchClassification;

public class SetDespatchClassificationCommandHandler
    : ICommandHandler<SetDespatchClassificationCommand, DocumentClassificationDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public SetDespatchClassificationCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<DocumentClassificationDto> Handle(
        SetDespatchClassificationCommand request,
        CancellationToken cancellationToken
    )
    {
        var despatch =
            await _db.Despatches.FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Despatch), request.Id);
        var classification = new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds).Normalized();
        await Classifications.EnsureKnownAsync(_directory, classification, cancellationToken);
        despatch.Classify(classification);
        await _db.SaveChangesAsync(cancellationToken);
        return new DocumentClassificationDto(despatch.Id, despatch.CategoryId, despatch.FolderId, despatch.TagIds);
    }
}
