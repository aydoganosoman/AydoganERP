using System;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Companies;
using TenantManagement.Application.Tenants;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants").RequireSuperAdmin();

        tenants.MapPost("/", async (CreateTenantCommand command, ISender sender, CancellationToken cancellationToken) =>
        {
            var created = await sender.Send(command with { Subdomain = command.Subdomain?.Trim().ToLowerInvariant() ?? "" },
                cancellationToken);

            return created is null
                ? Results.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.")
                : Results.Created($"/api/tenants/{created.TenantId}", new { Id = created.TenantId, created.Admin });
        });

        tenants.MapPost("/{id:guid}/admins", async (Guid id, GrantTenantAdminRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GrantTenantAdminCommand(id, request.Email), cancellationToken)));

        tenants.MapGet("/", async (string? search, bool? isActive, int? page, int? pageSize, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new ListTenantsQuery(search, isActive, page ?? 1, pageSize ?? 20), cancellationToken)));

        tenants.MapGet("/plans", () => Results.Ok(TenantPlans.All));

        tenants.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(await sender.Send(new GetTenantQuery(id), cancellationToken)));

        tenants.MapPost("/{id:guid}/suspend", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: false), cancellationToken);
            return Results.NoContent();
        });

        tenants.MapPost("/{id:guid}/reactivate", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            await sender.Send(new SetTenantActiveCommand(id, IsActive: true), cancellationToken);
            return Results.NoContent();
        });

        tenants.MapPut("/{id:guid}/plan", async (Guid id, ChangeTenantPlanRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(new { Plan = await sender.Send(new ChangeTenantPlanCommand(id, request.Plan), cancellationToken) }));

        tenants.MapPut("/{id:guid}/user-limit", async (Guid id, ChangeTenantUserLimitRequest request, ISender sender, CancellationToken cancellationToken) =>
            Results.Ok(new { UserLimit = await sender.Send(new ChangeTenantUserLimitCommand(id, request.Limit), cancellationToken) }));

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
            await sender.Send(new GetEInvoiceSettingsQuery(), cancellationToken) is { } settings ? Results.Ok(settings) : Results.NoContent())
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

public record GrantTenantAdminRequest(string Email);

public record ChangeTenantPlanRequest(string Plan);
public record ChangeTenantUserLimitRequest(int? Limit);

public record ChangeCompanyStatusRequest(CompanyStatus Status);
