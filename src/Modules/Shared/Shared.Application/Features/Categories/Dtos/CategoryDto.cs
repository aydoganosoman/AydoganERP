using Shared.Domain.Entities;

namespace Shared.Application.Features.Categories.Dtos;

public record CategoryDto(Guid Id, string Name, string? Description, Guid? ParentId, Guid? GroupId, bool IsActive)
{
    public static CategoryDto From(Category c) => new(c.Id, c.Name, c.Description, c.ParentId, c.GroupId, c.IsActive);
}
