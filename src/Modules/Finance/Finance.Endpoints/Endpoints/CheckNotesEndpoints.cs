using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.CheckNotes.Commands.BounceCheckNote;
using Finance.Application.Features.CheckNotes.Commands.CancelCheckNote;
using Finance.Application.Features.CheckNotes.Commands.CollectCheckNote;
using Finance.Application.Features.CheckNotes.Commands.CreateCheckNote;
using Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;
using Finance.Application.Features.CheckNotes.Commands.DepositCheckNote;
using Finance.Application.Features.CheckNotes.Commands.EndorseCheckNote;
using Finance.Application.Features.CheckNotes.Commands.PayCheckNote;
using Finance.Application.Features.CheckNotes.Commands.ReturnCheckNote;
using Finance.Application.Features.CheckNotes.Queries.GetCheckNoteById;
using Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class CheckNotesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/checks")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Checks & Notes");

        group.MapGet("/", async (
                ISender sender,
                CancellationToken ct,
                CheckNoteKind? kind = null,
                CheckNoteDirection? direction = null,
                CheckNoteStatus? status = null,
                Guid? customerId = null,
                string? currency = null,
                DateOnly? dueFrom = null,
                DateOnly? dueTo = null,
                string? q = null,
                int page = 1,
                int pageSize = 20,
                Guid? branchId = null,
                string? bankCode = null,
                Guid? bankAccountId = null) =>
            TypedResults.Ok(await sender.Send(
                new ListCheckNotesQuery(kind, direction, status, customerId, currency, dueFrom, dueTo, q, page, pageSize, branchId, bankCode, bankAccountId),
                ct)))
            .RequirePermission("finance.checks.read")
            .WithSummary("Çek ve senetleri listele")
            .WithDescription("Alınan/verilen çek ve senetleri sayfalı olarak listeler. Belge türü, yön, durum, cari, para birimi, banka kodu (`bankCode`), tahsil/banka hesabı (`bankAccountId`), şube (`branchId`), vade aralığı (`dueFrom`/`dueTo`) ve arama metni ile filtrelenebilir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetCheckNoteByIdQuery(id), ct)))
            .RequirePermission("finance.checks.read")
            .WithSummary("Çek/senet detayını getir")
            .WithDescription("Kimliği (`id`) verilen çek veya senedin güncel durumu, vadesi ve işlem geçmişini döndürür.");

        group.MapPost("/", async (CreateCheckNoteCommand command, ISender sender, CancellationToken ct) =>
        {
            var note = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/checks/{note.Id}", note);
        })
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni çek veya senet kaydet")
            .WithDescription("Portföye alınan veya cariye verilen yeni bir çek/senet kaydı oluşturur. `Idempotency-Key` zorunludur.");

        group.MapPost("/batch", async (CreateCheckNotesBatchCommand command, ISender sender, CancellationToken ct) =>
        {
            var notes = await sender.Send(command, ct);
            return TypedResults.Created("/api/finance/checks", notes);
        })
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Seri (çoklu) çek veya senet kaydet")
            .WithDescription("Ortak cari, banka ve döviz bilgileriyle 2 ila 60 adet ardışık çek veya senedi tek bir veritabanı transaction'ı içinde atomik olarak oluşturur. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/deposit", async (
                Guid id,
                CheckNoteAccountActionRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new DepositCheckNoteCommand(id, body.BankAccountId, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi bankaya tahsile ver")
            .WithDescription("Portföydeki alınan çek veya senedi belirtilen banka hesabına tahsil amaçlı teslim olarak işaretler. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/collect", async (
                Guid id,
                CheckNoteAccountActionRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CollectCheckNoteCommand(id, body.BankAccountId, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi tahsil et")
            .WithDescription("Alınan çek veya senedin tahsilatını tamamlayarak tutarı ilgili banka hesabına işler. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/pay", async (
                Guid id,
                CheckNoteAccountActionRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new PayCheckNoteCommand(id, body.BankAccountId, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Verilen çek/senedi öde")
            .WithDescription("Şirket tarafından verilen çek veya senedin belirtilen banka hesabından ödendiğini kaydeder. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/endorse", async (
                Guid id,
                CheckNoteEndorseRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new EndorseCheckNoteCommand(id, body.TargetCustomerId, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi ciro et")
            .WithDescription("Portföydeki müşteri çek veya senedini hedef cariye (`targetCustomerId`) ciro ederek borç mahsubunu işler. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/bounce", async (
                Guid id,
                CheckNoteEventRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new BounceCheckNoteCommand(id, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi karşılıksız işaretle")
            .WithDescription("Tahsil edilemeyen çek veya senedi karşılıksız (bounced) durumuna geçirir ve gerekli cari düzeltmelerini uygular. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/return", async (
                Guid id,
                CheckNoteEventRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ReturnCheckNoteCommand(id, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi iade et")
            .WithDescription("Alınan çek veya senedin ilgili cariye iade edildiğini kaydeder ve cari etkisini günceller. `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/cancel", async (
                Guid id,
                CheckNoteEventRequest body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelCheckNoteCommand(id, body.EventDate, body.Notes), ct)))
            .RequirePermission("finance.checks.manage")
            .RequireIdempotencyKey()
            .WithSummary("Çek/senedi iptal et")
            .WithDescription("Uygun durumdaki çek veya senedi iptal durumuna alır. `Idempotency-Key` zorunludur.");
    }
}

public sealed record CheckNoteAccountActionRequest(Guid BankAccountId, DateTime EventDate, string? Notes = null);
public sealed record CheckNoteEndorseRequest(Guid TargetCustomerId, DateTime EventDate, string? Notes = null);
public sealed record CheckNoteEventRequest(DateTime EventDate, string? Notes = null);
