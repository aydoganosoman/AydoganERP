using Identity.Application.Features.Roles.Common;

namespace Identity.Application.Features.Roles.Commands.UpdateRolePermissions;

public class UpdateRolePermissionsCommandValidator : RoleValidator<UpdateRolePermissionsCommand>
{
    public UpdateRolePermissionsCommandValidator()
    {
        ValidateRole(c => c.Name, c => c.Permissions);
    }
}
