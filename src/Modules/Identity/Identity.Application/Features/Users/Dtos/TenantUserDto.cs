namespace Identity.Application.Features.Users.Dtos;

public record TenantUserDto(Guid UserId, string Email, string Status, IReadOnlyList<UserAssignmentDto> Assignments);
