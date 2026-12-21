using BuildingBlocks.Application.Messaging;

namespace Identity.Application.Features.Auth.Commands.RegisterUser;

public record RegisterUserCommand(
    string Email,
    string Password,
    string? TenantName = null,
    string? Subdomain = null,
    string? CustomDomain = null,
    string? Plan = null) : ICommand<RegisterUserResult>;

public enum RegisterUserOutcome
{
    Success,
    BadRequest,
    Conflict
}

public record RegisterUserResult(
    RegisterUserOutcome Outcome,
    string? Error = null,
    Guid? UserId = null,
    string? Email = null,
    Guid? TenantId = null,
    bool TenantProvisioning = false);
