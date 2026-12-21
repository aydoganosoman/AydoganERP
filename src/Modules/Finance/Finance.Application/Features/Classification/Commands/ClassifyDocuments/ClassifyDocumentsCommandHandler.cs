using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Classification.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

namespace Finance.Application.Features.Classification.Commands.ClassifyDocuments;

public class ClassifyDocumentsCommandHandler : ICommandHandler<ClassifyDocumentsCommand, ClassifyDocumentsResult>
{
    private readonly IFinanceDbContext _db;
    private readonly IClassificationDirectory? _directory;

    public ClassifyDocumentsCommandHandler(IFinanceDbContext db, IEnumerable<IClassificationDirectory> directory)
    {
        _db = db;
        _directory = directory.FirstOrDefault();
    }

    public async Task<ClassifyDocumentsResult> Handle(ClassifyDocumentsCommand request, CancellationToken cancellationToken)
    {
        // Removing is always allowed, so a tag deleted from the shared module can still be taken off.
        await Classifications.EnsureKnownAsync(
            _directory,
            request.SetCategory ? request.CategoryId : null,
            request.SetFolder ? request.FolderId : null,
            request.AddTagIds,
            cancellationToken
        );

        var ids = request.Ids.Distinct().ToList();
        List<IClassifiedDocument> documents = request.Kind switch
        {
            ClassifiedDocumentKind.Invoice
                => [.. await _db.Invoices.Where(i => ids.Contains(i.Id)).ToListAsync(cancellationToken)],
            ClassifiedDocumentKind.Despatch
                => [.. await _db.Despatches.Where(d => ids.Contains(d.Id)).ToListAsync(cancellationToken)],
            _ => throw new ArgumentOutOfRangeException(nameof(request)),
        };

        foreach (var document in documents)
        {
            document.Reclassify(
                request.SetCategory,
                request.CategoryId,
                request.SetFolder,
                request.FolderId,
                request.AddTagIds,
                request.RemoveTagIds
            );
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new ClassifyDocumentsResult(documents.Count, ids.Count - documents.Count);
    }
}
