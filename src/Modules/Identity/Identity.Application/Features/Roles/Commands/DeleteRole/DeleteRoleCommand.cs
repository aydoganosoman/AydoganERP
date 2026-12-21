using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Roles.Commands.DeleteRole;

public record DeleteRoleCommand(Guid Id) : ICommand<bool>;
