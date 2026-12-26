using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Allocations.Commands.AllocatePayment;
using Finance.Application.Features.Allocations.Commands.RemoveAllocation;
using Finance.Application.Features.Allocations.Queries.ListOpenInvoices;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class PaymentAllocationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/allocations")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Payment Allocations");

        group.MapGet("/open-invoices", async (
                ISender sender,
                CancellationToken ct,
                Guid? customerId = null,
                InvoiceType? invoiceType = null,
                string? currency = null,
                DateOnly? asOf = null) =>
            TypedResults.Ok(await sender.Send(new ListOpenInvoicesQuery(customerId, invoiceType, currency, asOf), ct)))
            .RequirePermission("finance.read")
            .WithSummary("Açık (ödenmemiş) faturaları listele")
            .WithDescription("Ödeme/tahsilat eşleştirme (kapama) ekranları için kalan bakiyesi bulunan faturaları döndürür. Cari, fatura türü, para birimi ve tarih (`asOf`) ile filtrelenebilir.");

        group.MapPost("/", async (AllocatePaymentCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("finance.allocations.manage")
            .RequireIdempotencyKey()
            .WithSummary("Ödeme/tahsilatı faturaya eşleştir")
            .WithDescription("Bir finansal hareketi bir veya daha fazla açık fatura ile eşleştirerek fatura kapanışını kaydeder. `Idempotency-Key` zorunludur.");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new RemoveAllocationCommand(id), ct);
            return TypedResults.NoContent();
        })
            .RequirePermission("finance.allocations.manage")
            .WithSummary("Ödeme-fatura eşleştirmesini kaldır")
            .WithDescription("Daha önce yapılmış bir ödeme/tahsilat kapama kaydını kaldırarak faturayı yeniden açık bakiyeye döndürür.");
    }
}
