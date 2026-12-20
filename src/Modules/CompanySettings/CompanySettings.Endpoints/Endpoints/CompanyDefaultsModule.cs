using System.Threading;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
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

        var logo = app.MapGroup("/api/company-settings/logo");
        logo.MapGet(
                "/meta",
                async (ISender sender, CancellationToken ct) => Results.Ok(await sender.Send(new GetCompanyLogoMetaQuery(), ct))
            )
            .RequireAnyPermission(Readers);

        logo.MapGet(
                "/",
                async (HttpContext httpContext, ISender sender, CancellationToken ct) =>
                {
                    var result = await sender.Send(new DownloadCompanyLogoQuery(), ct);
                    return result is null
                        ? Results.NotFound()
                        : StoredFileHttpResults.FromDownload(httpContext, result.File, result.FileName, inline: true);
                }
            )
            .RequireAnyPermission(Readers);

        logo.MapPost(
                "/",
                async (IFormFile file, ISender sender, CancellationToken ct) =>
                {
                    await using var stream = file.OpenReadStream();
                    return Results.Ok(
                        await sender.Send(
                            new UploadCompanyLogoCommand(stream, file.FileName, file.ContentType, file.Length),
                            ct
                        )
                    );
                }
            )
            .RequirePermission("company.update")
            .DisableAntiforgery();

        logo.MapDelete(
                "/",
                async (ISender sender, CancellationToken ct) =>
                {
                    await sender.Send(new DeleteCompanyLogoCommand(), ct);
                    return Results.NoContent();
                }
            )
            .RequirePermission("company.update");
    }
}
