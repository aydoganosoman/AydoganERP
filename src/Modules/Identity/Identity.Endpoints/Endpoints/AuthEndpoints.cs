using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Idempotency;
using Carter;
using Identity.Application.Common;
using Identity.Application.Features.Auth.Commands.ExchangeTenantToken;
using Identity.Application.Features.Auth.Commands.LoginUser;
using Identity.Application.Features.Auth.Commands.RefreshToken;
using Identity.Application.Features.Auth.Commands.RegisterUser;
using Identity.Application.Features.Auth.Commands.RevokeAllRefreshTokens;
using Identity.Application.Features.Auth.Commands.RevokeRefreshToken;
using Identity.Application.Features.Auth.Commands.RevokeSession;
using Identity.Application.Features.Auth.Dtos;
using Identity.Application.Features.Auth.Queries.GetActiveSessions;
using Identity.Application.Features.Auth.Queries.GetCurrentUserMemberships;
using Identity.Application.Features.Auth.Queries.GetMyLoginHistory;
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
            LoginRequest request, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var (ip, userAgent, deviceName) = ExtractClientInfo(context, request.DeviceName);
            var response = await sender.Send(
                new LoginUserCommand(request.Email, request.Password, ip, userAgent, deviceName),
                ct);
            return response is null ? TypedResults.Unauthorized() : TypedResults.Ok(response);
        }).AllowAnonymous()
            .DisableIdempotency() // Each login intentionally creates a new session and login history record.
            .WithSummary("E-posta ve parola ile giriş yap")
            .WithDescription("Kullanıcı kimlik bilgilerini doğrulayarak kullanıcı kapsamlı JWT token'ı (`userToken`), yenileme belirteci (`refreshToken`) ve üye olunan kiracı listesini döndürür. Ayrıca son giriş ve giriş geçmişi bilgilerini kaydeder.");

        group.MapPost("/refresh", async Task<Results<Ok<RefreshTokenResponse>, UnauthorizedHttpResult>> (
            RefreshTokenRequest request, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var (ip, userAgent, deviceName) = ExtractClientInfo(context, request.DeviceName);
            var result = await sender.Send(
                new RefreshTokenCommand(
                    request.RefreshToken,
                    request.TenantId,
                    request.CompanyId,
                    request.BranchId,
                    request.AllBranches,
                    ip,
                    userAgent,
                    deviceName),
                ct);

            return result.Outcome == RefreshTokenOutcome.Success && result.Response is not null
                ? TypedResults.Ok(result.Response)
                : TypedResults.Unauthorized();
        }).AllowAnonymous()
            .DisableIdempotency() // Token rotation consumes the submitted refresh token and cannot replay an old response.
            .WithSummary("Yenileme belirteci ile oturumu yenile")
            .WithDescription("Geçerli `refreshToken` değerini döndürerek (rotation) yeni bir `userToken`, yeni `refreshToken` ve isteğe bağlı kiracı/şirket/şube kapsamlı erişim belirteci (`tenantAccess`) üretir. Önceden kullanılmış bir token tekrar gönderilirse tüm oturum ailesi iptal edilir.");

        group.MapPost("/logout", async Task<NoContent> (
            LogoutRequest request, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            var (ip, _, _) = ExtractClientInfo(context, null);
            await sender.Send(new RevokeRefreshTokenCommand(request.RefreshToken, ip), ct);
            return TypedResults.NoContent();
        }).AllowAnonymous()
            .DisableIdempotency() // Revoking a refresh token is naturally idempotent.
            .WithSummary("Çıkış yap (yenileme belirtecini iptal et)")
            .WithDescription("Gönderilen `refreshToken` kaydını iptal ederek ilgili oturumu sonlandırır.");

        group.MapPost("/logout-all", [Authorize] async Task<Results<NoContent, UnauthorizedHttpResult>> (
            HttpContext context, ISender sender, CancellationToken ct) =>
        {
            if (!TryGetUserId(context.User, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            var (ip, _, _) = ExtractClientInfo(context, null);
            await sender.Send(new RevokeAllRefreshTokensCommand(userId, ip), ct);
            return TypedResults.NoContent();
        })
            .DisableIdempotency() // Revoking all active refresh tokens is naturally idempotent.
            .WithSummary("Tüm cihazlardan çıkış yap")
            .WithDescription("Kimliği doğrulanmış kullanıcının tüm aktif yenileme belirteçlerini iptal eder.");

        group.MapGet("/sessions", [Authorize] async Task<Results<Ok<IReadOnlyList<ActiveSessionDto>>, UnauthorizedHttpResult>> (
            HttpContext context, ISender sender, CancellationToken ct) =>
        {
            if (!TryGetUserId(context.User, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(await sender.Send(new GetActiveSessionsQuery(userId), ct));
        })
            .WithSummary("Aktif oturumlarımı listele")
            .WithDescription("Kimliği doğrulanmış kullanıcının süresi dolmamış ve iptal edilmemiş aktif oturumlarını listeler.");

        group.MapDelete("/sessions/{sessionId:guid}", [Authorize] async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> (
            Guid sessionId, HttpContext context, ISender sender, CancellationToken ct) =>
        {
            if (!TryGetUserId(context.User, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            var (ip, _, _) = ExtractClientInfo(context, null);
            var revoked = await sender.Send(new RevokeSessionCommand(userId, sessionId, ip), ct);
            return revoked ? TypedResults.NoContent() : TypedResults.NotFound();
        })
            .WithSummary("Belirli bir oturumu sonlandır")
            .WithDescription("Kimliği doğrulanmış kullanıcının belirtilen oturumunu (veya oturum ailesini) iptal eder.");

        group.MapGet("/login-history", [Authorize] async Task<Results<Ok<IReadOnlyList<LoginHistoryDto>>, UnauthorizedHttpResult>> (
            HttpContext context, ISender sender, int limit = 50, CancellationToken ct = default) =>
        {
            if (!TryGetUserId(context.User, out var userId))
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(await sender.Send(new GetMyLoginHistoryQuery(userId, limit), ct));
        })
            .WithSummary("Giriş geçmişimi listele")
            .WithDescription("Kimliği doğrulanmış kullanıcının başarılı ve başarısız giriş denemelerini (tarih, IP, cihaz/tarayıcı) en yeniden eskiye listeler.");

        group.MapGet("/memberships", [Authorize] async Task<Results<Ok<IReadOnlyList<TenantMembershipDto>>, UnauthorizedHttpResult>> (
            HttpContext context, ISender sender, CancellationToken ct) =>
        {
            if (!TryGetUserId(context.User, out var userId))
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
            if (!TryGetUserId(context.User, out var userId))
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

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out userId);
    }

    private static (string? IpAddress, string? UserAgent, string? DeviceName) ExtractClientInfo(
        HttpContext context,
        string? explicitDeviceName)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString();
        var userAgent = context.Request.Headers.UserAgent.ToString();
        var deviceName = string.IsNullOrWhiteSpace(explicitDeviceName)
            ? context.Request.Headers["X-Device-Name"].FirstOrDefault()
            : explicitDeviceName;

        return (ip, userAgent, deviceName);
    }
}

public record LoginRequest(string Email, string Password, string? DeviceName = null);

public record RefreshTokenRequest(
    string RefreshToken,
    Guid? TenantId = null,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    bool? AllBranches = null,
    string? DeviceName = null);

public record LogoutRequest(string RefreshToken);

public record TokenExchangeRequest(
    Guid TenantId,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    bool? AllBranches = null);

public record RegisterUserResponse(Guid? UserId, string? Email, Guid? TenantId, bool TenantProvisioning);
