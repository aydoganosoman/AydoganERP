using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.BankAccounts.Commands.CreateBankAccount;
using CompanySettings.Application.Features.BankAccounts.Commands.DeleteBankAccount;
using CompanySettings.Application.Features.BankAccounts.Commands.UpdateBankAccount;
using CompanySettings.Application.Features.BankAccounts.Queries.ListBankAccounts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public class BankAccountsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var accounts = app.MapGroup("/api/company-settings/bank-accounts").WithTags("CompanySettings - Bank Accounts");

        accounts.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListBankAccountsQuery(), ct)))
            .RequirePermission("company.read")
            .WithSummary("Şirket banka hesaplarını listele")
            .WithDescription("Aktif şirkete ait IBAN ve banka hesabı tanımlarını listeler. Bu hesaplar fatura çıktılarında ve finans ayarlarında referans olarak kullanılır.");

        accounts.MapPost("/", async (CreateBankAccountCommand command, ISender sender, CancellationToken ct) =>
        {
            var account = await sender.Send(command, ct);
            return TypedResults.Created($"/api/company-settings/bank-accounts/{account.Id}", account);
        }).RequirePermission("company.update")
            .WithSummary("Şirket banka hesabı ekle")
            .WithDescription("Aktif şirket için yeni bir banka hesabı (banka adı, şube, IBAN, para birimi vb.) tanımlar.");

        accounts.MapPut("/{id:guid}", async (Guid id, UpdateBankAccountCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update")
            .WithSummary("Şirket banka hesabını güncelle")
            .WithDescription("Mevcut bir şirket banka hesabı tanımının bilgilerini günceller.");

        accounts.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteBankAccountCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("company.update")
            .WithSummary("Şirket banka hesabını sil")
            .WithDescription("Belirtilen şirket banka hesabı tanımını kaldırır.");
    }
}
