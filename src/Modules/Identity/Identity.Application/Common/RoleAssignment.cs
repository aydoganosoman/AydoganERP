namespace Identity.Application.Common;

public record RoleAssignment(Guid RoleId, Guid? CompanyId, Guid? BranchId = null);
