using Finance.Domain.Entities;
using FluentValidation.Results;
using Shared.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Features.Classification.Common;

/// <summary>Checks the chosen ids against the shared module and resolves names for lists.</summary>
public static class Classifications
{
    /// <summary>Most documents one bulk classification changes.</summary>
    public const int MaxBulk = 200;

    /// <summary>
    /// Fails with a validation error naming what the shared module does not have. Without the shared module (as in
    /// some tests) nothing is checked.
    /// </summary>
    public static async Task EnsureKnownAsync(
        IClassificationDirectory? directory,
        Guid? categoryId,
        Guid? folderId,
        IEnumerable<Guid>? tagIds,
        CancellationToken cancellationToken
    )
    {
        var tags = (tagIds ?? []).Where(t => t != Guid.Empty).Distinct().ToList();
        if (directory is null || (categoryId is null && folderId is null && tags.Count == 0))
        {
            return;
        }

        var options = await directory.GetAsync(null, cancellationToken);
        var failures = new List<ValidationFailure>();
        if (categoryId is { } category && category != Guid.Empty && options.Categories.All(c => c.Id != category))
        {
            failures.Add(new ValidationFailure("CategoryId", "Seçilen kategori bulunamadı."));
        }

        if (folderId is { } folder && folder != Guid.Empty && options.Folders.All(f => f.Id != folder))
        {
            failures.Add(new ValidationFailure("FolderId", "Seçilen klasör bulunamadı."));
        }

        var known = options.Tags.Select(t => t.Id).ToHashSet();
        if (tags.Any(t => !known.Contains(t)))
        {
            failures.Add(new ValidationFailure("TagIds", "Seçilen etiketlerden biri bulunamadı."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }

    public static Task EnsureKnownAsync(
        IClassificationDirectory? directory,
        DocumentClassification classification,
        CancellationToken cancellationToken
    ) =>
        EnsureKnownAsync(directory, classification.CategoryId, classification.FolderId, classification.TagIds, cancellationToken);

    /// <summary>
    /// Reads the names once for a page of documents; null when none of them is classified or there is no shared module.
    /// </summary>
    public static async Task<ClassificationLabeler?> LabelerAsync(
        IClassificationDirectory? directory,
        bool anyClassified,
        CancellationToken cancellationToken
    ) =>
        directory is null || !anyClassified ? null : new ClassificationLabeler(await directory.GetAsync(null, cancellationToken));

    /// <summary>
    /// Parses a comma-separated id list from a query string ("a,b"); empty for null or blank. A malformed id is a
    /// validation error.
    /// </summary>
    public static IReadOnlyList<Guid> ParseIds(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var ids = new List<Guid>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Guid.TryParse(part, out var id))
            {
                throw new ValidationException(new[] { new ValidationFailure(name, $"'{part}' geçerli bir kimlik değil.") });
            }

            ids.Add(id);
        }

        return ids.Distinct().ToList();
    }
}
