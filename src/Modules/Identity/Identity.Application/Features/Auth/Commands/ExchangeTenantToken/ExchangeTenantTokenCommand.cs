using BuildingBlocks.Application.Messaging;
using Identity.Application.Features.Auth.Dtos;

namespace Identity.Application.Features.Auth.Commands.ExchangeTenantToken;

public record ExchangeTenantTokenCommand(
    Guid UserId,
    Guid TenantId,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    bool? AllBranches = null)
    : ICommand<ExchangeTenantTokenResult>;

public record ExchangeTenantTokenResult(
    ExchangeTenantTokenOutcome Outcome,
    TokenExchangeResponse? Response = null,
    string? Error = null,
    string? DenialCode = null);
