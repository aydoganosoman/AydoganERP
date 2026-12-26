using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Commands.RefreshToken;

public record RefreshTokenResult(RefreshTokenOutcome Outcome, RefreshTokenResponse? Response = null);
