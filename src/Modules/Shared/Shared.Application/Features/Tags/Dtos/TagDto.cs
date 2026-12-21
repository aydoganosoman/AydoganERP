using Shared.Domain.Entities;

namespace Shared.Application.Features.Tags.Dtos;

public record TagDto(Guid Id, string Name, string? Color, Guid TagGroupId)
{
    public static TagDto From(Tag t) => new(t.Id, t.Name, t.Color, t.TagGroupId);
}
