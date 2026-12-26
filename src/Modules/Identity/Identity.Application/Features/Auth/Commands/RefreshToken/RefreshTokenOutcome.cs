namespace Identity.Application.Features.Auth.Commands.RefreshToken;

public enum RefreshTokenOutcome
{
    Success = 1,
    InvalidToken = 2,
    TokenReused = 3,
    UserNotFound = 4
}
