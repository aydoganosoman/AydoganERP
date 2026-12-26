using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using Carter;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Application.Features.Auth.Commands.LoginUser;
using Identity.Application.Features.Auth.Commands.RegisterUser;
using Identity.Application.Features.Auth.Dtos;
using Identity.Application.Features.Auth.Queries.GetCurrentUserMemberships;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class AuthEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity").WithTags("Identity - Auth");

        group.MapPost("/register", async Task<Results<Ok<RegisterUserResponse>, BadRequest<string>, Conflict<string>>> (
            RegisterUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.Outcome switch
            {
                RegisterUserOutcome.BadRequest => TypedResults.BadRequest(result.Error),
                RegisterUserOutcome.Conflict => TypedResults.Conflict(result.Error),
                _ => TypedResults.Ok(new RegisterUserResponse(
                    result.UserId,
                    result.Email,
                    result.TenantId,
                    result.TenantProvisioning))
            };
        }).AllowAnonymous()
            .WithSummary("Yeni kullanıcı ve kiracı kaydı oluştur")
            .WithDescription("Yeni bir kullanıcı hesabı kaydeder ve isteğe bağlı kiracı bilgileri verilmişse yeni kiracı (tenant) sağlama sürecini başlatır. Anonim olarak erişilebilir.");

        group.MapPost("/login", async Task<Results<Ok<LoginResponse>, UnauthorizedHttpResult>> (
            LoginUserCommand command, ISender sender, CancellationToken ct) =>
        {
            var response = await sender.Send(command, ct);
            return response is null ? TypedResults.Unauthorized() : TypedResults.Ok(response);
        }).AllowAnonymous()
            .WithSummary("E-posta ve parola ile giriş yap")
            .WithDescription("Kullanıcı kimlik bilgilerini doğrulayarak kullanıcı kapsamlı JWT token'ı (`userToken`) ve üye olunan kiracı listesini döndürür. Kiracı kapsamlı erişim için ardından `POST /api/identity/token` çağrılmalıdır.");

        group.MapGet("/memberships", [Authorize] async Task<Results<Ok<IReadOnlyList<TenantMembershipDto>>, UnauthorizedHttpResult>> (
            HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(await sender.Send(new GetCurrentUserMembershipsQuery(userId), ct));
        })
            .WithSummary("Mevcut kullanıcının kiracı üyeliklerini getir")
            .WithDescription("Kimliği doğrulanmış kullanıcının erişebildiği aktif kiracı ve şirket üyeliklerini listeler. Token değişimi öncesinde kiracı seçim ekranını beslemek için kullanılır.");

        group.MapPost("/token", [Authorize] async Task<Results<Ok<TokenExchangeResponse>, UnauthorizedHttpResult, ForbidHttpResult, BadRequest<string>, ProblemHttpResult>> (
            TokenExchangeRequest request, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            var result = await sender.Send(
                new ExchangeTenantTokenCommand(userId, request.TenantId, request.CompanyId, request.BranchId, request.AllBranches), ct);
            return result.Outcome switch
            {
                ExchangeTenantTokenOutcome.Unauthorized => TypedResults.Unauthorized(),
                ExchangeTenantTokenOutcome.Forbid => TypedResults.Forbid(),
                ExchangeTenantTokenOutcome.BadRequest => TypedResults.BadRequest(result.Error),
                ExchangeTenantTokenOutcome.TenantDenied => TypedResults.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: result.Error ?? TenantSuspended.Message,
                    extensions: new Dictionary<string, object?>
                    {
                        [TenantSuspended.CodeKey] = result.DenialCode ?? TenantSuspended.Code
                    }),
                _ => TypedResults.Ok(result.Response)
            };
        })
            .WithSummary("Kiracı, şirket ve şube kapsamlı token üret")
            .WithDescription("Geçerli kullanıcı token'ı ile seçilen kiracı (`tenantId`), şirket (`companyId`) ve şube (`branchId` veya yetkili kullanıcılar için `allBranches: true`) için erişim JWT'si döndürür. Kiracı askıya alınmış veya lisans süresi dolmuşsa `403` döner.");
    }
}

public record TokenExchangeRequest(
    Guid TenantId,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    bool? AllBranches = null);

public record RegisterUserResponse(Guid? UserId, string? Email, Guid? TenantId, bool TenantProvisioning);
