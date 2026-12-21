using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Dtos;

namespace Finance.Application.Features.Classification.Commands.ClassifyDocuments;

/// <summary>
/// Classifies many documents of one kind at once: sets the category and the folder when asked (null clears them),
/// adds and removes tags. Ids not found are counted, not failed.
/// </summary>
public record ClassifyDocumentsCommand(
    ClassifiedDocumentKind Kind,
    IReadOnlyList<Guid> Ids,
    bool SetCategory = false,
    Guid? CategoryId = null,
    bool SetFolder = false,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? AddTagIds = null,
    IReadOnlyList<Guid>? RemoveTagIds = null
) : ICommand<ClassifyDocumentsResult>, IFinanceRequest;
