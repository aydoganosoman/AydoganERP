using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Security;
using Carter;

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

            return Results.Ok(new
            {
                TotalPending = items.Sum(x => x.PendingCount),
                TotalFailed = items.Sum(x => x.FailedCount),
                Sources = items
            });
        });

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

            return Results.Ok(ordered);
        });

        group.MapPost("/dead-letters/{source}/{id:guid}/requeue", async (
            string source,
            Guid id,
            IEnumerable<IOutboxSource> sources,
            CancellationToken ct) =>
        {
            var target = sources.FirstOrDefault(s => s.Name.Equals(source, StringComparison.OrdinalIgnoreCase));
            if (target is null)
            {
                return Results.NotFound(new { Error = $"Outbox source '{source}' not found." });
            }

            var requeued = await target.RequeueAsync(id, ct);
            return requeued
                ? Results.Ok(new { Source = target.Name, Id = id, Requeued = true })
                : Results.NotFound(new { Error = $"Dead-letter message '{id}' not found in '{target.Name}'." });
        });
    }
}
