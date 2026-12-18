using Shared.Domain.Entities;

namespace Shared.Application.Models;

public record CategoryDto(Guid Id, string Name, string? Description, Guid? ParentId, Guid? GroupId, bool IsActive)
{
    public static CategoryDto From(Category c) => new(c.Id, c.Name, c.Description, c.ParentId, c.GroupId, c.IsActive);
}

public record GroupDto(Guid Id, string Name, string? Description, UsageArea UsageArea, bool IsActive)
{
    public static GroupDto From(Group g) => new(g.Id, g.Name, g.Description, g.UsageArea, g.IsActive);
}

public record FolderDto(Guid Id, string Name, Guid? ParentId, bool IsActive)
{
    public static FolderDto From(Folder f) => new(f.Id, f.Name, f.ParentId, f.IsActive);
}

public record TagGroupDto(Guid Id, string Name, UsageArea UsageArea, bool IsActive, IReadOnlyList<TagDto> Tags)
{
    public static TagGroupDto From(TagGroup tg) =>
        new(tg.Id, tg.Name, tg.UsageArea, tg.IsActive, tg.Tags.OrderBy(t => t.Name).Select(TagDto.From).ToList());
}

public record TagDto(Guid Id, string Name, string? Color, Guid TagGroupId)
{
    public static TagDto From(Tag t) => new(t.Id, t.Name, t.Color, t.TagGroupId);
}
