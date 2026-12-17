using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Companies;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tenants", async (CreateTenantDto dto, ITenantProvisioningService provisioning, CancellationToken cancellationToken) =>
        {
            var tenantId = await provisioning.CreateTenantAsync(
                new NewTenant(dto.Name, dto.Subdomain, dto.CustomDomain, dto.Plan, OwnerUserId: null),
                cancellationToken: cancellationToken);

            return tenantId is null
                ? Results.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.")
                : Results.Created($"/api/tenants/{tenantId}", new { Id = tenantId });
        }).RequireSuperAdmin();

        var companies = app.MapGroup("/api/companies");

        companies.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListCompaniesQuery(), cancellationToken)))
            .RequirePermission("company.read");

        companies.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetCompanyByIdQuery(id), cancellationToken)))
            .RequirePermission("company.read");

        companies.MapPost("/", async (CreateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var company = await sender.Send(command, cancellationToken);
            return Results.Created($"/api/companies/{company.Id}", company);
        }).RequirePermission("company.create");

        companies.MapPut("/{id:guid}", async (Guid id, UpdateCompanyCommand command, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("company.update");

        var einvoice = app.MapGroup("/api/company-settings/einvoice");

        einvoice.MapGet("/", async (ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetEInvoiceSettingsQuery(), cancellationToken)))
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapPut("/", async (SaveEInvoiceSettingsCommand command, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(command, cancellationToken)))
            .RequirePermission("einvoice.settings.manage");

        einvoice.MapDelete("/", async (ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new DeleteEInvoiceSettingsCommand(), cancellationToken);
            return Results.NoContent();
        }).RequirePermission("einvoice.settings.manage");

        companies.MapPatch("/{id:guid}/status", async (Guid id, ChangeCompanyStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new ChangeCompanyStatusCommand(id, request.Status), cancellationToken);
            return Results.NoContent();
        }).RequirePermission("company.update");
    }
}

public record CreateTenantDto(string Name, string Subdomain, string? CustomDomain, string Plan);

public record ChangeCompanyStatusRequest(CompanyStatus Status);
