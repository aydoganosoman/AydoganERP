namespace Identity.Application.Features.Users.Dtos;

public record UserAssignmentDto(Guid RoleId, string RoleName, Guid? CompanyId, Guid? BranchId = null);
