using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TenantManagement.Application.Companies;
using TenantManagement.Application.Tenants;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var tenants = app.MapGroup("/api/tenants").RequireSuperAdmin();

        tenants.MapPost("/", async (CreateTenantDto dto, ITenantProvisioningService provisioning, CancellationToken cancellationToken) =>
        {
            var errors = dto.Validate();
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors, title: "Bir veya daha fazla doğrulama hatası var.");
            }

            var tenantId = await provisioning.CreateTenantAsync(
                new NewTenant(dto.Name.Trim(), dto.Subdomain.Trim(), string.IsNullOrWhiteSpace(dto.CustomDomain) ? null : dto.CustomDomain.Trim(),
                    dto.Plan, OwnerUserId: null),
                cancellationToken: cancellationToken);

            return tenantId is null
                ? Results.Conflict("Bu alt alan adı ya da özel alan adı zaten kullanılıyor.")
                : Results.Created($"/api/tenants/{tenantId}", new { Id = tenantId });
        });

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

public record CreateTenantDto(string Name, string Subdomain, string? CustomDomain, string Plan)
{
    private static readonly Regex SubdomainPattern = new("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$", RegexOptions.Compiled);

    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length > 150)
        {
            errors[nameof(Name)] = ["Kiracı adı boş olamaz ve en fazla 150 karakter olabilir."];
        }

        if (string.IsNullOrWhiteSpace(Subdomain) || !SubdomainPattern.IsMatch(Subdomain.Trim().ToLowerInvariant()))
        {
            errors[nameof(Subdomain)] = ["Alt alan adı yalnızca harf, rakam ve tire içerebilir; tireyle başlayamaz ya da bitemez."];
        }

        if (CustomDomain is { Length: > 150 })
        {
            errors[nameof(CustomDomain)] = ["Özel alan adı en fazla 150 karakter olabilir."];
        }

        if (!TenantPlans.All.Contains(Plan))
        {
            errors[nameof(Plan)] = [$"Plan şunlardan biri olmalı: {string.Join(", ", TenantPlans.All)}."];
        }

        return errors;
    }
}

public record ChangeTenantPlanRequest(string Plan);

public record ChangeCompanyStatusRequest(CompanyStatus Status);
