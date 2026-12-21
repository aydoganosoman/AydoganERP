using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Users.Commands.ChangeUserStatus;

public record ChangeUserStatusCommand(Guid UserId, string Status) : ICommand<bool>;
