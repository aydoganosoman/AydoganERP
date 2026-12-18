using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

/// <summary>The defaults of the company in the caller's token.</summary>
public class CompanyDefaultsModule : ICarterModule
{
    /// <summary>Whoever opens a new invoice, despatch or product card reads the defaults it opens with.</summary>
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
        var defaults = app.MapGroup("/api/company-settings/defaults");
        defaults
            .MapGet(
                "/",
                async (ISender sender, CancellationToken ct) => Results.Ok(await sender.Send(new GetCompanyDefaultsQuery(), ct))
            )
            .RequireAnyPermission(Readers);
        defaults
            .MapPut(
                "/",
                async (SaveCompanyDefaultsCommand command, ISender sender, CancellationToken ct) =>
                    Results.Ok(await sender.Send(command, ct))
            )
            .RequirePermission("company.update");
    }
}
