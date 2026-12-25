using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using Carter;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Application.Features.Auth.Commands.LoginUser;
using Identity.Application.Features.Auth.Commands.RegisterUser;
using Identity.Application.Features.Auth.Queries.GetCurrentUserMemberships;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class AuthEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity").WithTags("Identity - Auth");

        group.MapPost("/register", async (RegisterUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.Outcome switch
            {
                RegisterUserOutcome.BadRequest => Results.BadRequest(result.Error),
                RegisterUserOutcome.Conflict => Results.Conflict(result.Error),
                _ => Results.Ok(new
                {
                    UserId = result.UserId,
                    Email = result.Email,
                    TenantId = result.TenantId,
                    TenantProvisioning = result.TenantProvisioning
                })
            };
        }).AllowAnonymous();

        group.MapPost("/login", async (LoginUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var response = await sender.Send(command, ct);
            return response is null ? Results.Unauthorized() : Results.Ok(response);
        }).AllowAnonymous();

        group.MapGet("/memberships", [Authorize] async (HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await sender.Send(new GetCurrentUserMembershipsQuery(userId), ct));
        });

        group.MapPost("/token", [Authorize] async (TokenExchangeRequest request, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Results.Unauthorized();
            }

            var result = await sender.Send(new ExchangeTenantTokenCommand(userId, request.TenantId, request.CompanyId), ct);
            return result.Outcome switch
            {
                ExchangeTenantTokenOutcome.Unauthorized => Results.Unauthorized(),
                ExchangeTenantTokenOutcome.Forbid => Results.Forbid(),
                ExchangeTenantTokenOutcome.BadRequest => Results.BadRequest(result.Error),
                ExchangeTenantTokenOutcome.TenantDenied => Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: result.Error ?? TenantSuspended.Message,
                    extensions: new Dictionary<string, object?>
                    {
                        [TenantSuspended.CodeKey] = result.DenialCode ?? TenantSuspended.Code
                    }),
                _ => Results.Ok(result.Response)
            };
        });
    }
}

public record TokenExchangeRequest(Guid TenantId, Guid? CompanyId = null);
