using Shared.Application.Features.Tags.Dtos;
using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.TagGroups.Dtos;

public record TagGroupDto(Guid Id, string Name, UsageArea UsageArea, bool IsActive, IReadOnlyList<TagDto> Tags)
{
    public static TagGroupDto From(TagGroup tg) =>
        new(tg.Id, tg.Name, tg.UsageArea, tg.IsActive, tg.Tags.OrderBy(t => t.Name).Select(TagDto.From).ToList());
}
