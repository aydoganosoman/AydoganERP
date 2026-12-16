using System;
using System.Linq;
using System.Threading.Tasks;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SystemReference.Infrastructure.Data;

namespace SystemReference.Endpoints.Endpoints;

public class SystemReferenceModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/system-reference");

        // 1. Get all cities
        group.MapGet("/cities", async (SystemReferenceDbContext db) =>
        {
            var cities = await db.Cities.OrderBy(c => c.Name).ToListAsync();
            return Results.Ok(cities);
        });

        // 2. Get districts by city id
        group.MapGet("/cities/{cityId:guid}/districts", async (Guid cityId, SystemReferenceDbContext db) =>
        {
            var districts = await db.Districts
                .Where(d => d.CityId == cityId)
                .OrderBy(d => d.Name)
                .ToListAsync();

            return Results.Ok(districts);
        });
    }
}
