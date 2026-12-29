using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.VatRates.Commands.BroadcastVatRate;
using CompanySettings.Application.Features.VatRates.Commands.CreateVatRate;
using CompanySettings.Application.Features.VatRates.Commands.DeleteVatRate;
using CompanySettings.Application.Features.VatRates.Commands.SyncDefaultVatRates;
using CompanySettings.Application.Features.VatRates.Commands.UpdateVatRate;
using CompanySettings.Application.Features.VatRates.Queries.ListVatRates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public sealed class VatRatesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var vatRates = app.MapGroup("/api/company-settings/vat-rates").WithTags("CompanySettings - VAT Rates");

        vatRates.MapGet("/", async (bool? isActive, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListVatRatesQuery(isActive), ct)))
            .RequirePermission("company.read")
            .WithSummary("Şirket KDV oranlarını listele")
            .WithDescription("Aktif şirkete tanımlanmış KDV oranlarını sıralama (`sortOrder`, `rate`) düzeninde listeler. `isActive` ile yalnızca aktif veya pasif oranlar filtrelenebilir.");

        vatRates.MapPost("/", async (CreateVatRateCommand command, ISender sender, CancellationToken ct) =>
        {
            var vatRate = await sender.Send(command, ct);
            return TypedResults.Created($"/api/company-settings/vat-rates/{vatRate.Id}", vatRate);
        }).RequirePermission("company.update")
            .WithSummary("Yeni KDV oranı tanımla")
            .WithDescription("Aktif şirket için yeni bir KDV oranı tanımı ekler. `isDefault: true` gönderilirse önceki varsayılan KDV oranı otomatik kaldırılır.");

        vatRates.MapPut("/{id:guid}", async (Guid id, UpdateVatRateCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update")
            .WithSummary("KDV oranını güncelle")
            .WithDescription("Mevcut bir şirket KDV oranı tanımının kod, ad, oran, ÖKC departman no, sıralama, aktiflik ve varsayılanlık bilgilerini günceller.");

        vatRates.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteVatRateCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("company.update")
            .WithSummary("KDV oranını sil")
            .WithDescription("Belirtilen şirket KDV oranı tanımını siler. Başka aktif oran varken varsayılan KDV oranı silinemez.");

        var adminVatRates = app.MapGroup("/api/admin/vat-rates")
            .RequireSuperAdmin()
            .WithTags("Admin - VAT Rates");

        adminVatRates.MapPost("/sync-defaults", async (
                Guid? tenantId,
                SyncDefaultVatRatesRequest? request,
                ISender sender,
                CancellationToken ct) =>
            {
                var targetTenantId = tenantId ?? request?.TenantId;
                return TypedResults.Ok(await sender.Send(new SyncDefaultVatRatesCommand(targetTenantId), ct));
            })
            .WithSummary("Varsayılan KDV oranlarını tüm şirketlere senkronize et")
            .WithDescription("Eksik olan varsayılan KDV oranlarını (KDV0, KDV1, KDV10, KDV20) tüm aktif şirketlere veya belirtilen kiracının şirketlerine ekler. Mevcut özel oranlar ve varsayılan KDV seçimi korunur. Yalnızca SuperAdmin erişebilir.");

        adminVatRates.MapPost("/broadcast", async (
                BroadcastVatRateCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .WithSummary("KDV oranını tüm şirketlere yay")
            .WithDescription("Belirtilen KDV oranını tüm aktif şirketlere veya seçili kiracının şirketlerine toplu olarak ekler. `overwriteExisting: true` gönderilirse aynı koda sahip mevcut kayıtlar güncellenir. Yalnızca SuperAdmin erişebilir.");
    }
}

public sealed record SyncDefaultVatRatesRequest(Guid? TenantId = null);
