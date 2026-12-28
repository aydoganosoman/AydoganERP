using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.Navigation.Commands.UpdateNavigationCatalog;
using TenantManagement.Application.Features.Navigation.Commands.UpdateTenantNavigationOverrides;
using TenantManagement.Application.Features.Navigation.Queries.GetErpNavigationMenu;
using TenantManagement.Application.Features.Navigation.Queries.GetNavigationCatalog;
using TenantManagement.Application.Features.Navigation.Queries.GetTenantNavigationOverrides;

namespace TenantManagement.Endpoints.Endpoints;

public sealed class NavigationEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var adminNavigation = app.MapGroup("/api/admin/navigation")
            .RequireSuperAdmin()
            .WithTags("TenantManagement - Navigation");

        adminNavigation.MapGet("/modules", async (
            bool? isVisible,
            string? parentModuleKey,
            ISender sender,
            CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetNavigationCatalogQuery(isVisible, parentModuleKey), ct)))
            .WithSummary("Küresel navigasyon modül kataloğunu getir")
            .WithDescription("ERP yan menüsündeki tüm üst modül gruplarını ve alt modülleri sıralı olarak döndürür. İsteğe bağlı görünürlük (`isVisible`) ve üst grup (`parentModuleKey`) filtrelerini destekler; yalnızca SuperAdmin erişebilir.");

        adminNavigation.MapPut("/modules", async (
            UpdateNavigationCatalogCommand command,
            ISender sender,
            CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .WithSummary("Küresel navigasyon modül kataloğunu güncelle")
            .WithDescription("ERP yan menü üst gruplarını ve alt modüllerini (üst grup taşıma, sıralama, görünürlük, lisans özelliği ve yetki eşleştirmeleri dahil) toplu olarak senkronize eder. Yalnızca SuperAdmin erişebilir.");

        adminNavigation.MapGet("/tenants/{tenantId:guid}/overrides", async (
            Guid tenantId,
            ISender sender,
            CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetTenantNavigationOverridesQuery(tenantId), ct)))
            .WithSummary("Kiracı navigasyon geçersiz kılmalarını getir")
            .WithDescription("Belirtilen kiracı için küresel menü kataloğundan farklılaştırılmış modül görünürlük, sıra ve grup taşıma ayarlarını listeler. Yalnızca SuperAdmin erişebilir.");

        adminNavigation.MapPut("/tenants/{tenantId:guid}/overrides", async (
            Guid tenantId,
            UpdateTenantNavigationOverridesRequest request,
            ISender sender,
            CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new UpdateTenantNavigationOverridesCommand(tenantId, request.Overrides), ct)))
            .WithSummary("Kiracı navigasyon geçersiz kılmalarını güncelle")
            .WithDescription("Belirtilen kiracının modül bazlı menü görünürlük, sıralama ve üst grup geçersiz kılmalarını günceller; tüm alanları boş (`null`) bırakılan kayıtlar silinerek küresel katalog değerine döndürülür. Yalnızca SuperAdmin erişebilir.");

        var erpNavigation = app.MapGroup("/api/navigation")
            .RequireAuthorization()
            .WithTags("TenantManagement - Navigation");

        erpNavigation.MapGet("/menu", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetErpNavigationMenuQuery(), ct)))
            .WithSummary("Aktif ERP yan menüsünü getir")
            .WithDescription("Küresel navigasyon kataloğunu, aktif kiracının geçersiz kılma ayarlarını, kiracının açık lisans özelliklerini (`FeatureKeys`) ve oturumdaki kullanıcının yetkilerini canlı birleştirerek görünür ERP yan menü ağacını döndürür.");
    }
}

public sealed record UpdateTenantNavigationOverridesRequest(
    IReadOnlyList<TenantNavigationOverrideInput> Overrides);
