using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Reports.Queries.GetAgingReport;
using Finance.Application.Features.Reports.Queries.GetCashFlowSummary;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class FinanceReportsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/reports")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Reports");

        group.MapGet("/aging", async (
                ISender sender,
                CancellationToken ct,
                InvoiceType invoiceType = InvoiceType.Outgoing,
                Guid? customerId = null,
                string? currency = null,
                DateOnly? asOf = null) =>
            TypedResults.Ok(await sender.Send(new GetAgingReportQuery(invoiceType, customerId, currency, asOf), ct)))
            .RequirePermission("finance.reports.read")
            .WithSummary("Vade yaşlandırma raporunu getir")
            .WithDescription("Açık faturaları vade dilimlerine göre gruplayarak alacak veya borç yaşlandırma analizi döndürür. Fatura türü, cari, para birimi ve rapor tarihi (`asOf`) ile filtrelenebilir.");

        group.MapGet("/cash-flow", async (
                ISender sender,
                CancellationToken ct,
                DateOnly? from = null,
                DateOnly? to = null,
                DateOnly? asOf = null) =>
            TypedResults.Ok(await sender.Send(new GetCashFlowSummaryQuery(from, to, asOf), ct)))
            .RequirePermission("finance.reports.read")
            .WithSummary("Nakit akışı özet raporunu getir")
            .WithDescription("Belirtilen dönem (`from`/`to`) ve referans tarihi (`asOf`) için nakit giriş/çıkışları ile beklenen tahsilat ve ödeme özetini döndürür.");
    }
}
