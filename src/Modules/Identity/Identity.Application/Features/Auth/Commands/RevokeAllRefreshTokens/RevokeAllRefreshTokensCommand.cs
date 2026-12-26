using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Auth.Commands.RevokeAllRefreshTokens;

public record RevokeAllRefreshTokensCommand(Guid UserId, string? IpAddress = null) : ICommand<int>;
