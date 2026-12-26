using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Auth.Commands.RevokeSession;

public record RevokeSessionCommand(Guid UserId, Guid SessionId, string? IpAddress = null) : ICommand<bool>;
