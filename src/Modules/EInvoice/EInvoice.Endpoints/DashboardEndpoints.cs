using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Application.Features.Dashboard.Queries.GetDashboardSummary;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace EInvoice.Endpoints;

public class DashboardEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Each section is filled only for the permissions the caller has; one of them is needed at all.
        app.MapGet(
                "/api/dashboard/summary",
                async (ISender sender, CancellationToken ct) => TypedResults.Ok(await sender.Send(new GetDashboardSummaryQuery(), ct))
            )
            .RequireAnyPermission("finance.read", "einvoice.read")
            .WithTags("EInvoice - Dashboard")
            .WithSummary("Dashboard özet verilerini getir")
            .WithDescription("Kullanıcının sahip olduğu izinlere göre doldurulan ana panel özetini döndürür. `finance.read` fatura ve irsaliye toplamlarını, `einvoice.read` ise gelen kutusu ve gönderim sayaçlarını doldurur.");
    }
}
