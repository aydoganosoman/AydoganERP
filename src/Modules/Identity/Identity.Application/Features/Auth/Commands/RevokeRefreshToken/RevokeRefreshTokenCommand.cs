using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Auth.Commands.RevokeRefreshToken;

public record RevokeRefreshTokenCommand(string RefreshToken, string? IpAddress = null) : ICommand<bool>;
