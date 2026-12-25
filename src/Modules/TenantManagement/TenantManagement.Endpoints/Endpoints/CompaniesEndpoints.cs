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
            .RequirePermission("company.read");

        companies.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(new GetCompanyByIdQuery(id), cancellationToken)))
            .RequirePermission("company.read");

        companies.MapPost("/", async (CreateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var company = await sender.Send(command, cancellationToken);
            return TypedResults.Created($"/api/companies/{company.Id}", company);
        }).RequirePermission("company.create");

        companies.MapPut("/{id:guid}", async (Guid id, UpdateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("company.update");

        companies.MapPatch("/{id:guid}/status", async (Guid id, ChangeCompanyStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ChangeCompanyStatusCommand(id, request.Status), cancellationToken);
            return TypedResults.NoContent();
        }).RequirePermission("company.update");

        var einvoice = app.MapGroup("/api/company-settings/einvoice").WithTags("TenantManagement - E-Invoice Settings");

        einvoice.MapGet("/", async Task<Results<Ok<EInvoiceSettingsDto>, NoContent>> (ISender sender, CancellationToken cancellationToken) =>
            await sender.Send(new GetEInvoiceSettingsQuery(), cancellationToken) is { } settings
                ? TypedResults.Ok(settings)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapPut("/", async (SaveEInvoiceSettingsCommand command, ISender sender, CancellationToken cancellationToken) =>
            TypedResults.Ok(await sender.Send(command, cancellationToken)))
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapDelete("/", async (ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteEInvoiceSettingsCommand(), cancellationToken);
            return TypedResults.NoContent();
        }).RequirePermission("einvoice.settings.manage");
    }
}

public record ChangeCompanyStatusRequest(CompanyStatus Status);
