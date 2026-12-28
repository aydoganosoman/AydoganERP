using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;
using CompanySettings.Application.Features.CodeCounters.Queries.ListCodeCounters;
using CompanySettings.Contracts.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public sealed class CodeCountersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var counters = app.MapGroup("/api/company-settings/code-counters").WithTags("CompanySettings - Code Counters");

        counters.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListCodeCountersQuery(), ct)))
            .RequirePermission("company.read")
            .WithSummary("Stok ve cari kod sayaçlarını listele")
            .WithDescription("Aktif şirkete ait stok (SKU) ve cari kod sayaçlarının ön ek, hane uzunluğu, son sıra no ve otomatik üretim ayarlarını döndürür.");

        counters.MapPut("/", async (UpsertCodeCountersCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("company.update")
            .WithSummary("Stok ve cari kod sayaçlarını güncelle")
            .WithDescription("Gönderilen sayaç tanımlarını (stok ve/veya cari) toplu olarak kaydeder veya günceller.");

        counters.MapPut("/{counterType}", async (
                CodeCounterType counterType,
                UpdateCodeCounterRequest body,
                ISender sender,
                CancellationToken ct) =>
        {
            var results = await sender.Send(
                new UpsertCodeCountersCommand([
                    new UpsertCodeCounterItem(counterType, body.Prefix, body.DigitLength, body.LastNumber, body.AutoGenerate)
                ]),
                ct);
            return TypedResults.Ok(results.First(r => r.CounterType == counterType));
        })
            .RequirePermission("company.update")
            .WithSummary("Tekil kod sayacını güncelle")
            .WithDescription("Belirtilen türdeki (`Product` veya `Customer`) kod sayacının ön ek, hane uzunluğu, son numara ve otomatik üretim ayarını günceller.");
    }
}

public sealed record UpdateCodeCounterRequest(
    string Prefix,
    int DigitLength = 5,
    long LastNumber = 0,
    bool AutoGenerate = true);
