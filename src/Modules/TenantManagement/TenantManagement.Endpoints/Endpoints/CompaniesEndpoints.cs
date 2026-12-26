using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Features.Companies.Commands.ChangeCompanyStatus;
using TenantManagement.Application.Features.Companies.Commands.CreateCompany;
using TenantManagement.Application.Features.Companies.Commands.DeleteEInvoiceSettings;
using TenantManagement.Application.Features.Companies.Commands.SaveEInvoiceSettings;
using TenantManagement.Application.Features.Companies.Commands.UpdateCompany;
using TenantManagement.Application.Features.Companies.Dtos;
using TenantManagement.Application.Features.Companies.Queries.GetCompanyById;
using TenantManagement.Application.Features.Companies.Queries.GetEInvoiceSettings;
using TenantManagement.Application.Features.Companies.Queries.ListCompanies;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;

namespace TenantManagement.Endpoints.Endpoints;

public class CompaniesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var companies = app.MapGroup("/api/companies").WithTags("TenantManagement - Companies");

        companies.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new ListCompaniesQuery(), cancellationToken)))
            .RequirePermission("company.read")
            .WithSummary("Şirketleri listele")
            .WithDescription("Aktif kiracı altındaki tüm şirket kayıtlarını ve temel vergi/durum bilgilerini döndürür.");

        companies.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new GetCompanyByIdQuery(id), cancellationToken)))
            .RequirePermission("company.read")
            .WithSummary("Şirket detayını getir")
            .WithDescription("Kimliği (`id`) verilen şirketin unvan, vergi, adres ve iletişim bilgilerini döndürür.");

        companies.MapPost("/", async (CreateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var company = await sender.Send(command, cancellationToken);
            return TypedResults.Created($"/api/companies/{company.Id}", company);
        }).RequirePermission("company.create")
            .WithSummary("Yeni şirket oluştur")
            .WithDescription("Aktif kiracı altında yeni bir şirket kartı tanımlar. Kiracının şirket kotası kontrol edilir.");

        companies.MapPut("/{id:guid}", async (Guid id, UpdateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("company.update")
            .WithSummary("Şirket bilgilerini güncelle")
            .WithDescription("Belirtilen şirketin unvan, vergi, ticaret sicil, adres ve iletişim bilgilerini günceller.");

        companies.MapPatch("/{id:guid}/status", async (Guid id, ChangeCompanyStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ChangeCompanyStatusCommand(id, request.Status), cancellationToken);
            return TypedResults.NoContent();
        }).RequirePermission("company.update")
            .WithSummary("Şirket durumunu değiştir")
            .WithDescription("Şirketi aktif veya pasif duruma alır. Pasif şirketlerde yeni işlem yapılması kısıtlanır.");

        var einvoice = app.MapGroup("/api/company-settings/einvoice").WithTags("TenantManagement - E-Invoice Settings");

        einvoice.MapGet("/", async Task<Results<Ok<EInvoiceSettingsDto>, NoContent>> (ISender sender, CancellationToken cancellationToken) =>
            await sender.Send(new GetEInvoiceSettingsQuery(), cancellationToken) is { } settings
                ? TypedResults.Ok(settings)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.settings.manage")
            .WithSummary("E-Belge entegratör ayarlarını getir")
            .WithDescription("Aktif şirketin e-Fatura/e-İrsaliye entegratör yapılandırmasını döndürür. Henüz ayar yapılmamışsa `204 No Content` döner.");

        einvoice.MapPut("/", async (SaveEInvoiceSettingsCommand command, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(command, cancellationToken)))
            .RequirePermission("einvoice.settings.manage")
            .WithSummary("E-Belge entegratör ayarlarını kaydet")
            .WithDescription("Aktif şirket için entegratör seçimi, kimlik bilgileri ve gönderici/alıcı etiketlerini şifreli olarak kaydeder veya günceller.");

        einvoice.MapDelete("/", async (ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteEInvoiceSettingsCommand(), cancellationToken);
            return TypedResults.NoContent();
        }).RequirePermission("einvoice.settings.manage")
            .WithSummary("E-Belge entegratör ayarlarını sil")
            .WithDescription("Aktif şirkete ait kayıtlı e-Fatura/e-İrsaliye entegratör yapılandırmasını ve kimlik bilgilerini kaldırır.");
    }
}

public record ChangeCompanyStatusRequest(CompanyStatus Status);
