using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.Defaults.Commands.SaveCompanyDefaults;
using CompanySettings.Application.Features.Defaults.Queries.GetCompanyDefaults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

/// <summary>The defaults of the company in the caller's token.</summary>
public class CompanyDefaultsEndpoints : ICarterModule
{
    private static readonly string[] Readers =
    [
        "company.read",
        "finance.read",
        "finance.create",
        "finance.update",
        "product.create",
        "product.update",
    ];

    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var defaults = app.MapGroup("/api/company-settings/defaults").WithTags("CompanySettings - Defaults");

        defaults
            .MapGet("/", async (ISender sender, CancellationToken ct) =>
                TypedResults.Ok(await sender.Send(new GetCompanyDefaultsQuery(), ct)))
            .RequireAnyPermission(Readers);

        defaults
            .MapPut("/", async (SaveCompanyDefaultsCommand command, ISender sender, CancellationToken ct) =>
                TypedResults.Ok(await sender.Send(command, ct)))
            .RequirePermission("company.update");
    }
}
