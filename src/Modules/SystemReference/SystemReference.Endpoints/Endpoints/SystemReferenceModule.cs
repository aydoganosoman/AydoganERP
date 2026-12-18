using System;
using System.Globalization;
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
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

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

        // 3. GİB unit codes (UN/ECE Rec 20) for product cards and document lines
        group.MapGet("/unit-codes", async (SystemReferenceDbContext db) =>
        {
            var units = await db.UnitCodes.AsNoTracking()
                .OrderBy(u => u.SortOrder)
                .Select(u => new { u.Code, u.Name })
                .ToListAsync();
            return Results.Ok(units);
        });

        // 3b. GİB VAT exemption reason codes; ?kind= narrows to one of GİB's lists (Kismi, Tam, Otv, ...)
        group.MapGet("/vat-exemption-codes", async (string? kind, SystemReferenceDbContext db) =>
        {
            var query = db.VatExemptionCodes.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(kind))
            {
                var wanted = kind.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                query = query.Where(c => wanted.Contains(c.Group));
            }

            var codes = await query.OrderBy(c => c.SortOrder).Select(c => new { c.Code, c.Name, c.Group }).ToListAsync();
            return Results.Ok(codes);
        });

        // 3c. GİB withholding (tevkifat) codes with the withheld share of the VAT
        group.MapGet("/withholding-codes", async (SystemReferenceDbContext db) =>
        {
            var codes = await db.WithholdingCodes.AsNoTracking().OrderBy(c => c.Code)
                .Select(c => new { c.Code, c.Name, c.RatePercent })
                .ToListAsync();
            return Results.Ok(codes);
        });

        // 4. Tax offices, optionally searched by name or code and filtered by city (plate code or city id)
        group.MapGet("/tax-offices", async (string? q, string? cityPlateCode, Guid? cityId, SystemReferenceDbContext db) =>
        {
            var plate = cityPlateCode?.Trim();
            if (cityId.HasValue)
            {
                plate = await db.Cities.Where(c => c.Id == cityId.Value).Select(c => c.PlateCode).FirstOrDefaultAsync();
                if (plate is null)
                    return Results.Ok(Array.Empty<object>());
            }

            var query = db.TaxOffices.AsNoTracking();
            if (!string.IsNullOrEmpty(plate))
                query = query.Where(t => t.CityPlateCode == plate.PadLeft(2, '0'));

            // A few hundred rows at most: search in memory so Turkish casing (İ/ı) matches.
            var offices = await query.ToListAsync();
            var term = q?.Trim().ToLower(Turkish);
            var result = offices
                .Where(t => string.IsNullOrEmpty(term) || t.Name.ToLower(Turkish).Contains(term) || t.Code.StartsWith(term))
                .OrderBy(t => t.CityName, StringComparer.Create(Turkish, false))
                .ThenBy(t => t.Name, StringComparer.Create(Turkish, false))
                .Select(t => new { t.Code, t.Name, t.CityPlateCode, t.CityName });
            // Nothing to narrow by: a pick-list's first screenful is enough.
            return Results.Ok(string.IsNullOrEmpty(plate) && string.IsNullOrEmpty(term) ? result.Take(100) : result);
        });
    }
}
