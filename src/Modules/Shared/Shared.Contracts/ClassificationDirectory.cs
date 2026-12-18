namespace Shared.Contracts;

/// <summary>Where a category or tag is used; a group or tag group marked for none of these is offered everywhere.</summary>
public enum ClassificationUsage
{
    /// <summary>Cari kartlar.</summary>
    Customer = 1,

    /// <summary>Stok kartları.</summary>
    Stock = 2,

    /// <summary>Faturalar ve irsaliyeler.</summary>
    Document = 4,
}

/// <param name="Path">The name under its parents, e.g. "Satış / Yurt içi".</param>
public record ClassificationCategory(Guid Id, string Name, string Path, Guid? ParentId, bool IsActive);

/// <param name="Path">The name under its parents, e.g. "2026 / Aralık".</param>
public record ClassificationFolder(Guid Id, string Name, string Path, Guid? ParentId, bool IsActive);

/// <param name="IsActive">Whether the tag's group is active; a tag has no state of its own.</param>
public record ClassificationTag(Guid Id, string Name, string? Color, Guid TagGroupId, string TagGroupName, bool IsActive);

public record ClassificationOptions(
    IReadOnlyList<ClassificationCategory> Categories,
    IReadOnlyList<ClassificationFolder> Folders,
    IReadOnlyList<ClassificationTag> Tags
);

/// <summary>
/// Reads the current company's categories, folders and tags, for modules that classify their records with them.
/// Implemented by the shared module.
/// </summary>
public interface IClassificationDirectory
{
    /// <summary>
    /// Every category, folder and tag, passive ones included. With <paramref name="usage"/>, only the categories whose
    /// group and the tags whose tag group are offered there; folders have no usage area.
    /// </summary>
    Task<ClassificationOptions> GetAsync(ClassificationUsage? usage = null, CancellationToken cancellationToken = default);
}
