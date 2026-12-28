using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Banks.Commands.CreateCompanyBank;
using Finance.Application.Features.Banks.Commands.UpdateCompanyBank;
using Finance.Application.Features.Banks.Queries.GetCompanyBankById;
using Finance.Application.Features.Banks.Queries.ListCompanyBanks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finance.Endpoints.Endpoints;

public sealed class CompanyBanksEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/banks")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Banks");

        group.MapGet("/", async (string? q, bool? isActive, string? sortBy, ISender sender, CancellationToken ct,
                bool sortDesc = false) =>
            TypedResults.Ok(await sender.Send(new ListCompanyBanksQuery(q, isActive, sortBy, sortDesc), ct)))
            .RequirePermission("finance.accounts.read")
            .WithSummary("Şirket ana banka kartlarını listele")
            .WithDescription("Şirketin çalıştığı ana banka profillerini alt hesap, POS, kredi kartı ve çek/senet hesap sayılarıyla listeler. Arama (`q`), aktiflik (`isActive`) ile filtrelenebilir; `sortBy` (`bankName`, `bankCode`) ve `sortDesc` ile sıralanabilir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCompanyBankByIdQuery(id), ct)))
            .RequirePermission("finance.accounts.read")
            .WithSummary("Ana banka kartı detayını getir")
            .WithDescription("Belirtilen ana banka profilinin şube, yetkili, kredi/POS limitleri ve bağlı alt hesap özet sayılarını döndürür.");

        group.MapPost("/", async (CreateCompanyBankCommand command, ISender sender, CancellationToken ct) =>
        {
            var bank = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/banks/{bank.Id}", bank);
        })
            .RequirePermission("finance.accounts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni ana banka kartı oluştur")
            .WithDescription("Şirket için yeni bir ana banka profili (şube, yetkili, kredi/POS limitleri) oluşturur. `Idempotency-Key` zorunludur.");

        group.MapPut("/{id:guid}", async (Guid id, UpdateCompanyBankCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.accounts.manage")
            .WithSummary("Ana banka kartını güncelle")
            .WithDescription("Mevcut bir ana banka profilinin şube, yetkili, iletişim, limit ve aktiflik bilgilerini günceller.");
    }
}
