namespace Identity.Application.Features.Roles.Dtos;

public record RoleDto(Guid Id, string Name, bool IsSystem, IReadOnlyList<string> Permissions);
