using System;
using System.Threading.Tasks;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using BuildingBlocks.Domain.Interfaces;
using Inventory.Domain.Entities;
using Inventory.Infrastructure.Data;

namespace Inventory.Endpoints.Endpoints;

public class InventoryModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products");

        // 1. Create product
        group.MapPost("/", async (CreateProductDto dto, InventoryDbContext db, ITenantContext tenantContext) =>
        {
            if (!tenantContext.TenantId.HasValue)
            {
                return Results.BadRequest("Active tenant could not be resolved. Please provide a valid X-Tenant-Id header or JWT.");
            }

            // Run within a transaction as required by pg_config setting in PgBouncer transaction mode
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var product = new Product(
                    Guid.NewGuid(),
                    dto.Name,
                    dto.Sku,
                    dto.Price,
                    dto.StockQuantity
                );
                
                db.Products.Add(product);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Results.Created($"/api/products/{product.Id}", product);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Results.Problem(ex.Message);
            }
        });

        // 2. List products (automatically isolated by EF Core Tenant query filter & RLS)
        group.MapGet("/", async (InventoryDbContext db, ITenantContext tenantContext) =>
        {
            if (!tenantContext.TenantId.HasValue)
            {
                return Results.BadRequest("Active tenant could not be resolved. Please provide a valid X-Tenant-Id header or JWT.");
            }

            // Run within a transaction as required by pg_config setting in PgBouncer transaction mode
            await using var transaction = await db.Database.BeginTransactionAsync();
            var products = await db.Products.ToListAsync();
            await transaction.CommitAsync();

            return Results.Ok(new { TenantId = tenantContext.TenantId, Products = products });
        });
    }
}

public record CreateProductDto(string Name, string Sku, decimal Price, int StockQuantity);
