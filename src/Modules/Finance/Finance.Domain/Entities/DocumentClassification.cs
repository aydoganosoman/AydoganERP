using BuildingBlocks.Domain.Common;

namespace Finance.Domain.Entities;

/// <summary>
/// How the company files a document: a category, a folder and tags from the shared module. It is internal
/// information that never reaches GİB, so it can change on an issued document too.
/// </summary>
public sealed record DocumentClassification(Guid? CategoryId = null, Guid? FolderId = null, IReadOnlyList<Guid>? TagIds = null)
{
    public const int MaxTags = 20;

    public static DocumentClassification None => new();

    /// <summary>Empty ids are dropped, tags kept once each in the order given.</summary>
    public DocumentClassification Normalized()
    {
        var tags = (TagIds ?? []).Where(t => t != Guid.Empty).Distinct().ToList();
        Guard.Against(tags.Count > MaxTags, $"Bir belgeye en fazla {MaxTags} etiket eklenebilir.");
        return new DocumentClassification(
            CategoryId == Guid.Empty ? null : CategoryId,
            FolderId == Guid.Empty ? null : FolderId,
            tags
        );
    }
}

/// <summary>A document that can be classified; both invoices and despatches are.</summary>
public interface IClassifiedDocument
{
    Guid Id { get; }
    Guid? CategoryId { get; }
    Guid? FolderId { get; }
    List<Guid> TagIds { get; }

    /// <summary>Replaces the category, folder and tags.</summary>
    void Classify(DocumentClassification classification);
}

public static class ClassifiedDocumentExtensions
{
    /// <summary>
    /// Changes what is asked and keeps the rest: the category and folder only when <paramref name="setCategory"/> and
    /// <paramref name="setFolder"/> say so, the tags by adding and removing.
    /// </summary>
    public static void Reclassify(
        this IClassifiedDocument document,
        bool setCategory,
        Guid? categoryId,
        bool setFolder,
        Guid? folderId,
        IEnumerable<Guid>? addTagIds,
        IEnumerable<Guid>? removeTagIds
    )
    {
        var remove = (removeTagIds ?? []).ToHashSet();
        var tags = document.TagIds.Where(t => !remove.Contains(t)).Concat(addTagIds ?? []).ToList();
        document.Classify(
            new DocumentClassification(
                setCategory ? categoryId : document.CategoryId,
                setFolder ? folderId : document.FolderId,
                tags
            )
        );
    }
}
