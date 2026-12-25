using Shared.Domain.Entities;
using Shared.Domain.Enums;

namespace Shared.Application.Features.Groups.Dtos;

public record GroupDto(Guid Id, string Name, string? Description, UsageArea UsageArea, bool IsActive)
{
    public static GroupDto From(Group g) => new(g.Id, g.Name, g.Description, g.UsageArea, g.IsActive);
}
