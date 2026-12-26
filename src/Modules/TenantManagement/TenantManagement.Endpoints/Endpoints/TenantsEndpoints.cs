using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.Tenants.Commands.ChangeTenantPlan;
using TenantManagement.Application.Features.Tenants.Commands.ChangeTenantUserLimit;
using TenantManagement.Application.Features.Tenants.Commands.CreateTenant;
using TenantManagement.Application.Features.Tenants.Commands.GrantTenantAdmin;
using TenantManagement.Application.Features.Tenants.Commands.ResetTenantFeatures;
using TenantManagement.Application.Features.Tenants.Commands.SetTenantActive;
using TenantManagement.Application.Features.Tenants.Commands.SetTenantFeature;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantLicense;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantProfile;
using TenantManagement.Application.Features.Tenants.Commands.UpdateTenantQuotas;
using TenantManagement.Application.Features.Tenants.Queries.GetTenant;
using TenantManagement.Application.Features.Tenants.Queries.GetTenantsSummary;
using TenantManagement.Application.Features.Tenants.Queries.ListTenants;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants")
            .RequireSuperAdmin()
            .WithTags("TenantManagement - Tenants");

        tenants.MapPost("/", async Task<Results<Created<CreateTenantResponse>, Conflict<string>>> (
            CreateTenantCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var created = await sender.Send(command with { Subdomain = command.Subdomain?.Trim().ToLowerInvariant() ?? "" },
                cancellationToken);

            return created is null
                ? TypedResults.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.")
                : TypedResults.Created($"/api/tenants/{created.TenantId}", new CreateTenantResponse(created.TenantId, created.Admin));
        })
            .WithSummary("Yeni kiracı (tenant) oluştur")
            .WithDescription("Yeni bir kiracı hesabı, ilk yönetici ataması ve plan/lisans bilgisiyle birlikte oluşturur. Alt alan adı veya özel alan adı çakışırsa `409 Conflict` döner; yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/admins", async (Guid id, GrantTenantAdminRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new GrantTenantAdminCommand(id, request.Email), cancellationToken)))
            .WithSummary("Kiracıya yönetici yetkisi ver")
            .WithDescription("Belirtilen e-posta adresindeki kullanıcıya ilgili kiracı için yönetici (TenantAdmin) rolü tanımlar. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/", async (
            string? search,
            bool? isActive,
            string? plan,
            string? licenseStatus,
            int? expiringWithinDays,
            bool? missingBillingInfo,
            string? sortBy,
            bool? sortDesc,
            int? page,
            int? pageSize,
            ISender sender,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListTenantsQuery(
                search, isActive, plan, licenseStatus, expiringWithinDays, missingBillingInfo,
                sortBy, sortDesc ?? true, page ?? 1, pageSize ?? 20), cancellationToken)))
            .WithSummary("Kiracıları listele")
            .WithDescription("Tüm kiracıları arama, aktiflik, plan, lisans durumu, bitiş süresi ve eksik fatura bilgisi filtreleriyle sayfalı olarak listeler. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/summary", async (ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new GetTenantsSummaryQuery(), cancellationToken)))
            .WithSummary("Kiracı özet istatistiklerini getir")
            .WithDescription("Toplam, aktif, deneme süresindeki ve süresi dolmak üzere olan kiracı sayılarını yönetim paneli için özetler. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/plans", () => TypedResults.Ok(TenantPlans.All))
            .WithSummary("Plan kodlarını listele")
            .WithDescription("Sistemde tanımlı tüm abonelik plan adlarını döndürür. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/plans/catalog", () => TypedResults.Ok(TenantPlans.Catalog))
            .WithSummary("Plan kataloğunu getir")
            .WithDescription("Abonelik planlarının varsayılan kota, limit ve özelliklerini içeren ayrıntılı kataloğunu döndürür. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/features/catalog", () => TypedResults.Ok(FeatureCatalog.All))
            .WithSummary("Özellik (feature) kataloğunu getir")
            .WithDescription("Kiracılara ayrı ayrı açılıp kapatılabilen tüm modül ve özellik anahtarlarını döndürür. Yalnızca SuperAdmin erişebilir.");

        tenants.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new GetTenantQuery(id), cancellationToken)))
            .WithSummary("Kiracı detayını getir")
            .WithDescription("Belirtilen kiracının profil, lisans, kota, faturalama ve özellik ayarlarını ayrıntılı olarak döndürür. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}", async (Guid id, UpdateTenantProfileRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new UpdateTenantProfileCommand(id, request.Name, request.CustomDomain), cancellationToken);
            return TypedResults.NoContent();
        })
            .WithSummary("Kiracı profil bilgilerini güncelle")
            .WithDescription("Kiracının görünen adını ve özel alan adını (`customDomain`) günceller. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}/license", async (Guid id, UpdateTenantLicenseRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(new EffectiveLicenseStatusResponse(
                await sender.Send(new UpdateTenantLicenseCommand(
                    id, request.LicenseStatus, request.LicenseStartsAt, request.LicenseEndsAt, request.TrialEndsAt, request.GracePeriodDays),
                    cancellationToken))))
            .WithSummary("Kiracı lisansını güncelle")
            .WithDescription("Kiracının lisans durumunu, başlangıç/bitiş ve deneme tarihleri ile ek süresini (`gracePeriodDays`) günceller ve etkin lisans durumunu döndürür. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/suspend", async (Guid id, SuspendTenantRequest? request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: false, request?.Reason), cancellationToken);
            return TypedResults.NoContent();
        })
            .WithSummary("Kiracıyı askıya al")
            .WithDescription("Kiracıyı pasifleştirerek kullanıcılarının sisteme giriş yapmasını ve token değişimini engeller; isteğe bağlı neden (`reason`) kaydedilebilir. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/reactivate", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: true), cancellationToken);
            return TypedResults.NoContent();
        })
            .WithSummary("Askıdaki kiracıyı yeniden aktifleştir")
            .WithDescription("Daha önce askıya alınmış kiracıyı yeniden aktif duruma getirerek kullanıcı erişimini açar. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}/plan", async (Guid id, ChangeTenantPlanRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(new TenantPlanResponse(await sender.Send(new ChangeTenantPlanCommand(id, request.Plan), cancellationToken))))
            .WithSummary("Kiracı planını değiştir")
            .WithDescription("Kiracının abonelik planını günceller ve plan değişikliğine bağlı varsayılanları uygular. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}/user-limit", async (Guid id, ChangeTenantUserLimitRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(new TenantUserLimitResponse(await sender.Send(new ChangeTenantUserLimitCommand(id, request.Limit), cancellationToken))))
            .WithSummary("Kiracı kullanıcı limitini değiştir")
            .WithDescription("Kiracı için izin verilen maksimum kullanıcı sayısını günceller; `null` gönderildiğinde plan varsayılanına döner. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}/quotas", async (Guid id, UpdateTenantQuotasRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new UpdateTenantQuotasCommand(
                id,
                request.UserLimitOverride,
                request.CompanyLimitOverride,
                request.StorageQuotaMbOverride,
                request.MonthlyEInvoiceLimitOverride), cancellationToken)))
            .WithSummary("Kiracı kota geçersiz kılmalarını güncelle")
            .WithDescription("Kullanıcı, şirket, depolama (MB) ve aylık e-fatura limitlerini plan varsayılanlarından bağımsız olarak geçersiz kılar (`null` değer plan varsayılanına döndürür). Yalnızca SuperAdmin erişebilir.");

        tenants.MapPut("/{id:guid}/features/{featureKey}", async (Guid id, string featureKey, SetTenantFeatureRequest request, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new SetTenantFeatureCommand(id, featureKey, request.IsEnabled), cancellationToken)))
            .WithSummary("Kiracı özellik bayrağını ayarla")
            .WithDescription("Belirtilen özelliğin (`featureKey`) kiracı için açık/kapalı durumunu geçersiz kılar; `null` gönderildiğinde plan varsayılanı geçerli olur. Yalnızca SuperAdmin erişebilir.");

        tenants.MapPost("/{id:guid}/features/reset", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ResetTenantFeaturesCommand(id), cancellationToken);
            return TypedResults.NoContent();
        })
            .WithSummary("Kiracı özelliklerini plana sıfırla")
            .WithDescription("Kiracı üzerinde yapılan tüm özel özellik açma/kapatma geçersiz kılmalarını temizleyerek mevcut plan varsayılanlarına döndürür. Yalnızca SuperAdmin erişebilir.");
    }
}

public record CreateTenantResponse(Guid Id, TenantAdminGrant Admin);
public record EffectiveLicenseStatusResponse(string EffectiveLicenseStatus);
public record TenantPlanResponse(string Plan);
public record TenantUserLimitResponse(int? UserLimit);

public record GrantTenantAdminRequest(string Email);
public record UpdateTenantProfileRequest(string Name, string? CustomDomain);
public record SuspendTenantRequest(string? Reason);
public record UpdateTenantLicenseRequest(
    LicenseStatus LicenseStatus,
    DateTime? LicenseStartsAt,
    DateTime? LicenseEndsAt,
    DateTime? TrialEndsAt,
    int GracePeriodDays);
public record ChangeTenantPlanRequest(string Plan);
public record ChangeTenantUserLimitRequest(int? Limit);
public record UpdateTenantQuotasRequest(
    int? UserLimitOverride,
    int? CompanyLimitOverride,
    int? StorageQuotaMbOverride,
    int? MonthlyEInvoiceLimitOverride);
public record SetTenantFeatureRequest(bool? IsEnabled);
