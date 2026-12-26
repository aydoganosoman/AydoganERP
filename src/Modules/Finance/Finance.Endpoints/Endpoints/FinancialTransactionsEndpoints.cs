using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Transactions.Commands.CreateCollection;
using Finance.Application.Features.Transactions.Commands.CreateIncomeExpense;
using Finance.Application.Features.Transactions.Commands.CreatePayment;
using Finance.Application.Features.Transactions.Commands.CreateTransfer;
using Finance.Application.Features.Transactions.Commands.ReverseTransaction;
using Finance.Application.Features.Transactions.Queries.GetTransactionById;
using Finance.Application.Features.Transactions.Queries.ListTransactions;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class FinancialTransactionsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/transactions")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Financial Transactions");

        group.MapGet("/", async (
                ISender sender,
                CancellationToken ct,
                FinancialTransactionType? transactionType = null,
                Guid? accountId = null,
                Guid? customerId = null,
                string? currency = null,
                DateOnly? from = null,
                DateOnly? to = null,
                bool includeReversed = false,
                string? q = null,
                int page = 1,
                int pageSize = 20,
                Guid? branchId = null) =>
            TypedResults.Ok(await sender.Send(
                new ListTransactionsQuery(transactionType, accountId, customerId, currency, from, to, includeReversed, q, page, pageSize, branchId),
                ct)))
            .RequirePermission("finance.transactions.read")
            .WithSummary("Finansal hareketleri listele")
            .WithDescription("Tahsilat, ödeme, virman ve gelir/gider işlemlerini sayfalı olarak listeler. İşlem türü, hesap, cari, para birimi, tarih aralığı, ters kayıtlar (`includeReversed`) ve arama ile filtrelenebilir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetTransactionByIdQuery(id), ct)))
            .RequirePermission("finance.transactions.read")
            .WithSummary("Finansal hareket detayını getir")
            .WithDescription("Kimliği (`id`) verilen finansal işlemin hesap, cari ve fatura kapama ayrıntılarını döndürür.");

        group.MapPost("/collections", async (CreateCollectionCommand command, ISender sender, CancellationToken ct) =>
        {
            var tx = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/transactions/{tx.Id}", tx);
        })
            .RequirePermission("finance.transactions.create")
            .RequireIdempotencyKey()
            .WithSummary("Tahsilat kaydı oluştur")
            .WithDescription("Cariden kasa/banka hesabına para girişi (tahsilat) kaydeder ve cari/hesap bakiyelerini günceller. Mükerrer kaydı önlemek için `Idempotency-Key` zorunludur.");

        group.MapPost("/payments", async (CreatePaymentCommand command, ISender sender, CancellationToken ct) =>
        {
            var tx = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/transactions/{tx.Id}", tx);
        })
            .RequirePermission("finance.transactions.create")
            .RequireIdempotencyKey()
            .WithSummary("Ödeme kaydı oluştur")
            .WithDescription("Kasa/banka hesabından cariye para çıkışı (ödeme) kaydeder ve cari/hesap bakiyelerini günceller. Mükerrer kaydı önlemek için `Idempotency-Key` zorunludur.");

        group.MapPost("/transfers", async (CreateTransferCommand command, ISender sender, CancellationToken ct) =>
        {
            var tx = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/transactions/{tx.Id}", tx);
        })
            .RequirePermission("finance.transactions.create")
            .RequireIdempotencyKey()
            .WithSummary("Hesaplar arası virman yap")
            .WithDescription("Bir finansal hesaptan diğerine bakiye transferi (virman) kaydeder. Mükerrer transferi önlemek için `Idempotency-Key` zorunludur.");

        group.MapPost("/income-expense", async (CreateIncomeExpenseCommand command, ISender sender, CancellationToken ct) =>
        {
            var tx = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/transactions/{tx.Id}", tx);
        })
            .RequirePermission("finance.transactions.create")
            .RequireIdempotencyKey()
            .WithSummary("Gelir veya gider kaydı oluştur")
            .WithDescription("Cari bağlantısı olmayan doğrudan gelir veya gider hareketini ilgili finansal hesaba işler. Mükerrer kaydı önlemek için `Idempotency-Key` zorunludur.");

        group.MapPost("/{id:guid}/reverse", async (
                Guid id,
                [FromBody] ReverseTransactionRequest? body,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ReverseTransactionCommand(id, body?.ReversalDate, body?.Reason), ct)))
            .RequirePermission("finance.transactions.reverse")
            .RequireIdempotencyKey()
            .WithSummary("Finansal hareketi ters kayıtla iptal et")
            .WithDescription("Mevcut bir finansal hareketi silmek yerine ters kayıt oluşturarak etkisini geri alır. Mükerrer ters kaydı önlemek için `Idempotency-Key` zorunludur.");
    }
}

public sealed record ReverseTransactionRequest(DateTime? ReversalDate = null, string? Reason = null);
