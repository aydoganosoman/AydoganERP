namespace Identity.Application.Features.Auth.Commands.ExchangeTenantToken;

public enum ExchangeTenantTokenOutcome
{
    Success,
    Unauthorized,
    Forbid,
    BadRequest,
    TenantDenied
}
