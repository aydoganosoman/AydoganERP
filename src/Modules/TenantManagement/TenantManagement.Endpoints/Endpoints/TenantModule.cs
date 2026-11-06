using System;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using BuildingBlocks.Application.Interfaces;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;
using TenantManagement.Contracts.Events;

namespace TenantManagement.Endpoints.Endpoints;

public class TenantModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/tenants", async (CreateTenantDto dto, MasterDbContext masterDb, IEventBus eventBus) =>
        {
            var tenant = new Tenant(
                Guid.NewGuid(),
                dto.Name,
                dto.Subdomain,
                dto.CustomDomain,
                dto.Plan
            );
            masterDb.Tenants.Add(tenant);
            await masterDb.SaveChangesAsync();

            // Publish Integration Event to notify other modules (like Identity)
            var integrationEvent = new TenantCreatedIntegrationEvent(
                tenant.Id,
                tenant.Name,
                tenant.Subdomain,
                tenant.CustomDomain
            );
            await eventBus.PublishAsync(integrationEvent);

            return Results.Created($"/api/tenants/{tenant.Id}", tenant);
        });
    }
}

public record CreateTenantDto(string Name, string Subdomain, string? CustomDomain, string Plan);
