using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AydoganERP.WebAPI.Endpoints;

public sealed class OutboxAdminModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/outbox")
            .WithTags("System - Outbox Admin")
            .RequireSuperAdmin();

        group.MapGet("/summary", async (IEnumerable<IOutboxSource> sources, CancellationToken ct) =>
        {
            var items = new List<OutboxSourceSummary>();
            foreach (var source in sources)
            {
                items.Add(await source.GetSummaryAsync(ct));
            }

            return TypedResults.Ok(new OutboxSummaryResponse(
                items.Sum(x => x.PendingCount),
                items.Sum(x => x.FailedCount),
                items));
        })
        .WithSummary("Outbox kuyruk özetini getir")
        .WithDescription("Tüm modüllerdeki bekleyen (pending) ve başarısız (dead-letter) transactional outbox mesaj sayılarını kaynak bazında ve toplam olarak döndürür. Yalnızca SuperAdmin erişebilir.");

        group.MapGet("/dead-letters", async (
            IEnumerable<IOutboxSource> sources,
            string? source,
            int? limit,
            CancellationToken ct) =>
        {
            var effectiveLimit = Math.Clamp(limit ?? 100, 1, 500);
            var selected = string.IsNullOrWhiteSpace(source)
                ? sources
                : sources.Where(s => s.Name.Equals(source, StringComparison.OrdinalIgnoreCase));

            var results = new List<DeadLetterOutboxDto>();
            foreach (var item in selected)
            {
                results.AddRange(await item.GetDeadLettersAsync(effectiveLimit, ct));
            }

            var ordered = results
                .OrderByDescending(r => r.FailedOn)
                .Take(effectiveLimit)
                .ToList();

            return TypedResults.Ok(ordered);
        })
        .WithSummary("Dead-letter mesajlarını listele")
        .WithDescription("Kalıcı olarak başarısız olmuş outbox mesajlarını en yeniden eskiye doğru listeler. İsteğe bağlı olarak kaynak adı (`source`) ve kayıt limiti (`limit`, 1-500) ile filtrelenebilir; yalnızca SuperAdmin erişebilir.");

        group.MapPost("/dead-letters/{source}/{id:guid}/requeue", async Task<Results<Ok<RequeueOutboxResponse>, NotFound<ErrorMessageResponse>>> (
            string source,
            Guid id,
            IEnumerable<IOutboxSource> sources,
            CancellationToken ct) =>
        {
            var target = sources.FirstOrDefault(s => s.Name.Equals(source, StringComparison.OrdinalIgnoreCase));
            if (target is null)
            {
                return TypedResults.NotFound(new ErrorMessageResponse($"Outbox source '{source}' not found."));
            }

            var requeued = await target.RequeueAsync(id, ct);
            return requeued
                ? TypedResults.Ok(new RequeueOutboxResponse(target.Name, id, true))
                : TypedResults.NotFound(new ErrorMessageResponse($"Dead-letter message '{id}' not found in '{target.Name}'."));
        })
        .WithSummary("Dead-letter mesajını yeniden kuyruğa al")
        .WithDescription("Belirtilen kaynak (`source`) ve kimlikteki başarısız outbox mesajını tekrar işlenmek üzere yeniden kuyruğa alır. Hata giderildikten sonra mesajın yeniden yayınlanmasını sağlar; yalnızca SuperAdmin erişebilir.");
    }
}

public sealed record OutboxSummaryResponse(long TotalPending, long TotalFailed, IReadOnlyList<OutboxSourceSummary> Sources);
public sealed record RequeueOutboxResponse(string Source, Guid Id, bool Requeued);
public sealed record ErrorMessageResponse(string Error);
