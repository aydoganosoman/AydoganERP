using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Accounts.Commands.CreateAccount;
using Finance.Application.Features.Accounts.Commands.DeleteAccount;
using Finance.Application.Features.Accounts.Commands.SetAccountActive;
using Finance.Application.Features.Accounts.Commands.SetDefaultAccount;
using Finance.Application.Features.Accounts.Commands.UpdateAccount;
using Finance.Application.Features.Accounts.Queries.GetAccountById;
using Finance.Application.Features.Accounts.Queries.ListAccounts;
using Finance.Application.Features.Transactions.Queries.ExportAccountStatement;
using Finance.Application.Features.Transactions.Queries.GetAccountStatement;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public sealed class FinancialAccountsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/accounts")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Financial Accounts");

        group.MapGet("/", async (FinancialAccountType? accountType, string? currency, bool? isActive, string? q,
                Guid? branchId, bool? isDefault, string? sortBy, ISender sender, CancellationToken ct,
                bool sortDesc = false) =>
            TypedResults.Ok(await sender.Send(new ListAccountsQuery(accountType, currency, isActive, q, branchId, isDefault, sortBy, sortDesc), ct)))
            .RequirePermission("finance.accounts.read")
            .WithSummary("Kasa ve banka hesaplarını listele")
            .WithDescription("Finansal hesapları (kasa, banka, POS, çek/senet vb.) güncel bakiyeleri, şube ve varsayılanlık bilgileriyle listeler. Hesap türü (`accountType`), para birimi, aktiflik, varsayılanlık (`isDefault`), şube (`branchId`) ve arama (`q`) ile filtrelenebilir; `sortBy` (`branchName`, `isDefault`, `name`, `currentBalance`) ve `sortDesc` ile sıralanabilir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetAccountByIdQuery(id), ct)))
            .RequirePermission("finance.accounts.read")
            .WithSummary("Finansal hesap detayını getir")
            .WithDescription("Kimliği (`id`) verilen kasa, banka veya POS hesabının tanım ve bakiye bilgilerini döndürür.");

        group.MapPost("/", async (CreateAccountCommand command, ISender sender, CancellationToken ct) =>
        {
            var account = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/accounts/{account.Id}", account);
        })
            .RequirePermission("finance.accounts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni finansal hesap oluştur")
            .WithDescription("Yeni bir kasa, banka veya POS hesabı (isteğe bağlı açılış bakiyesiyle) tanımlar. Mükerrer hesap oluşturmayı önlemek için `Idempotency-Key` zorunludur.");

        group.MapPut("/{id:guid}", async (Guid id, UpdateAccountCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.accounts.manage")
            .WithSummary("Finansal hesabı güncelle")
            .WithDescription("Belirtilen kasa, banka veya POS hesabının ad, şube (`branchId`), banka profili (`bankProfileId`), IBAN bağlantısı ve açıklama gibi üst verilerini günceller.");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteAccountCommand(id), ct);
            return TypedResults.NoContent();
        })
            .RequirePermission("finance.accounts.manage")
            .WithSummary("Finansal hesabı sil")
            .WithDescription("Hareketi, bağlı çek/senet kaydı, alt POS/takas hesabı veya varsayılan şube bağlantısı olmayan kasa ve finans hesaplarını kalıcı olarak siler. Aksi halde açıklayıcı Türkçe mesajla 400 Bad Request döndürür.");

        group.MapPost("/{id:guid}/set-default", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDefaultAccountCommand(id), ct)))
            .RequirePermission("finance.accounts.manage")
            .RequireIdempotencyKey()
            .WithSummary("Hesabı şube varsayılanı yap")
            .WithDescription("Belirtilen finansal hesabı kendi şubesi, hesap türü ve para birimi için varsayılan hesap olarak işaretler; önceki varsayılanı otomatik kaldırır. `Idempotency-Key` zorunludur.");

        group.MapPatch("/{id:guid}/active", async (Guid id, SetAccountActiveRequest body, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new SetAccountActiveCommand(id, body.IsActive), ct);
            return TypedResults.NoContent();
        })
            .RequirePermission("finance.accounts.manage")
            .WithSummary("Finansal hesabın aktiflik durumunu değiştir")
            .WithDescription("Belirtilen finansal hesabı aktif veya pasif duruma getirir.");

        group.MapGet("/{id:guid}/statement", async (Guid id, ISender sender, CancellationToken ct,
                DateOnly? from = null, DateOnly? to = null) =>
            TypedResults.Ok(await sender.Send(new GetAccountStatementQuery(id, from, to), ct)))
            .RequirePermission("finance.transactions.read")
            .WithSummary("Finansal hesap ekstresini getir")
            .WithDescription("Seçilen hesabın belirtilen tarih aralığındaki (`from`/`to`) giriş/çıkış hareketlerini ve yürüyen bakiyesini döndürür.");

        group.MapGet("/{id:guid}/statement/export", async (Guid id, ISender sender, CancellationToken ct,
                DateOnly? from = null, DateOnly? to = null) =>
        {
            var file = await sender.Send(new ExportAccountStatementQuery(id, from, to), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.transactions.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Hesap ekstresini CSV olarak dışa aktar")
            .WithDescription("Belirtilen finansal hesabın seçili tarih aralığındaki ekstresini Excel uyumlu CSV dosyası olarak indirir.");
    }
}

public sealed record SetAccountActiveRequest(bool IsActive);
