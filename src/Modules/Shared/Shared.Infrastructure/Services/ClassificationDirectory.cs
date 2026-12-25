using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;
using Shared.Contracts.Enums;
using Shared.Domain.Enums;

namespace Shared.Infrastructure.Services;

/// <summary>The current company's categories, folders and tags, for modules that classify their records.</summary>
public class ClassificationDirectory : IClassificationDirectory
{
    private const string PathSeparator = " / ";

    private readonly SharedDbContext _db;

    public ClassificationDirectory(SharedDbContext db) => _db = db;

    public async Task<ClassificationOptions> GetAsync(
        ClassificationUsage? usage = null,
        CancellationToken cancellationToken = default
    )
    {
        var area = usage is { } u ? (UsageArea)(int)u : UsageArea.None;

        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var groups = await _db
                .Groups.AsNoTracking()
                .Select(g => new { g.Id, g.UsageArea })
                .ToDictionaryAsync(g => g.Id, g => g.UsageArea, cancellationToken);
            var categories = await _db
                .Categories.AsNoTracking()
                .Select(c => new Node(c.Id, c.Name, c.ParentId, c.IsActive, c.GroupId))
                .ToListAsync(cancellationToken);
            var folders = await _db
                .Folders.AsNoTracking()
                .Select(f => new Node(f.Id, f.Name, f.ParentId, f.IsActive, null))
                .ToListAsync(cancellationToken);
            var tags = await _db
                .Tags.AsNoTracking()
                .Join(
                    _db.TagGroups.AsNoTracking(),
                    t => t.TagGroupId,
                    g => g.Id,
                    (t, g) =>
                        new
                        {
                            t.Id,
                            t.Name,
                            t.Color,
                            t.TagGroupId,
                            GroupName = g.Name,
                            g.UsageArea,
                            g.IsActive,
                        }
                )
                .ToListAsync(cancellationToken);

            bool Offered(Guid? groupId) =>
                area == UsageArea.None
                || groupId is not { } id
                || !groups.TryGetValue(id, out var marked)
                || UsageAreas.Covers(marked, area);

            var categoryPaths = Paths(categories);
            var folderPaths = Paths(folders);
            return new ClassificationOptions(
                categories
                    .Where(c => Offered(c.GroupId))
                    .Select(c => new ClassificationCategory(c.Id, c.Name, categoryPaths[c.Id], c.ParentId, c.IsActive))
                    .OrderBy(c => c.Path, StringComparer.Create(Turkish, true))
                    .ToList(),
                folders
                    .Select(f => new ClassificationFolder(f.Id, f.Name, folderPaths[f.Id], f.ParentId, f.IsActive))
                    .OrderBy(f => f.Path, StringComparer.Create(Turkish, true))
                    .ToList(),
                tags.Where(t => area == UsageArea.None || UsageAreas.Covers(t.UsageArea, area))
                    .OrderBy(t => t.GroupName, StringComparer.Create(Turkish, true))
                    .ThenBy(t => t.Name, StringComparer.Create(Turkish, true))
                    .Select(t => new ClassificationTag(t.Id, t.Name, t.Color, t.TagGroupId, t.GroupName, t.IsActive))
                    .ToList()
            );
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    private static readonly System.Globalization.CultureInfo Turkish = new("tr-TR");

    private sealed record Node(Guid Id, string Name, Guid? ParentId, bool IsActive, Guid? GroupId);

    /// <summary>Each node's name under its parents; a loop or a missing parent ends the path.</summary>
    private static Dictionary<Guid, string> Paths(IReadOnlyList<Node> nodes)
    {
        var byId = nodes.ToDictionary(n => n.Id);
        var paths = new Dictionary<Guid, string>();
        foreach (var node in nodes)
        {
            var names = new List<string>();
            var seen = new HashSet<Guid>();
            for (var current = node; current is not null && seen.Add(current.Id); )
            {
                names.Add(current.Name);
                current = current.ParentId is { } parent ? byId.GetValueOrDefault(parent) : null;
            }

            names.Reverse();
            paths[node.Id] = string.Join(PathSeparator, names);
        }

        return paths;
    }
}
