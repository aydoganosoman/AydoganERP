using Finance.Application.Features.Classification.Dtos;
using Shared.Contracts;

namespace Finance.Application.Features.Classification.Common;

/// <summary>Turns a document's ids into the names lists show.</summary>
public sealed class ClassificationLabeler
{
    private readonly Dictionary<Guid, string> _categories;
    private readonly Dictionary<Guid, string> _folders;
    private readonly Dictionary<Guid, DocumentTagDto> _tags;

    public ClassificationLabeler(ClassificationOptions options)
    {
        _categories = options.Categories.ToDictionary(c => c.Id, c => c.Path);
        _folders = options.Folders.ToDictionary(f => f.Id, f => f.Path);
        _tags = options.Tags.ToDictionary(t => t.Id, t => new DocumentTagDto(t.Id, t.Name, t.Color, t.TagGroupName));
    }

    public ClassificationLabelsDto? Label(Guid? categoryId, Guid? folderId, IReadOnlyList<Guid> tagIds)
    {
        if (categoryId is null && folderId is null && tagIds.Count == 0)
        {
            return null;
        }

        return new ClassificationLabelsDto(
            categoryId is { } c ? _categories.GetValueOrDefault(c) : null,
            folderId is { } f ? _folders.GetValueOrDefault(f) : null,
            tagIds.Where(_tags.ContainsKey).Select(t => _tags[t]).ToList()
        );
    }
}
