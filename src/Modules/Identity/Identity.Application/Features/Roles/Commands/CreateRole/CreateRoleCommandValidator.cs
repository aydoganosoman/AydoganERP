using Identity.Application.Features.Roles.Common;

namespace Identity.Application.Features.Roles.Commands.CreateRole;

public class CreateRoleCommandValidator : RoleValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        ValidateRole(c => c.Name, c => c.Permissions);
    }
}
