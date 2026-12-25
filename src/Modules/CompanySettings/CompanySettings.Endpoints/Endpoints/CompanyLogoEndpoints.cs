using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using BuildingBlocks.Infrastructure.Storage;
using Carter;
using CompanySettings.Application.Features.Logo.Commands.DeleteCompanyLogo;
using CompanySettings.Application.Features.Logo.Commands.UploadCompanyLogo;
using CompanySettings.Application.Features.Logo.Queries.DownloadCompanyLogo;
using CompanySettings.Application.Features.Logo.Queries.GetCompanyLogoMeta;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public class CompanyLogoEndpoints : ICarterModule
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
        var logo = app.MapGroup("/api/company-settings/logo").WithTags("CompanySettings - Logo");

        logo.MapGet("/meta", async (ISender sender, CancellationToken ct) =>
                TypedResults.Ok(await sender.Send(new GetCompanyLogoMetaQuery(), ct)))
            .RequireAnyPermission(Readers);

        logo.MapGet("/", async (HttpContext httpContext, ISender sender, CancellationToken ct) =>
            {
                var result = await sender.Send(new DownloadCompanyLogoQuery(), ct);
                return result is null
                    ? Results.NotFound()
                    : StoredFileHttpResults.FromDownload(httpContext, result.File, result.FileName, inline: true);
            })
            .RequireAnyPermission(Readers)
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .Produces(StatusCodes.Status404NotFound);

        logo.MapPost("/", async (IFormFile file, ISender sender, CancellationToken ct) =>
            {
                await using var stream = file.OpenReadStream();
                return TypedResults.Ok(
                    await sender.Send(
                        new UploadCompanyLogoCommand(stream, file.FileName, file.ContentType, file.Length),
                        ct));
            })
            .RequirePermission("company.update")
            .DisableAntiforgery();

        logo.MapDelete("/", async (ISender sender, CancellationToken ct) =>
            {
                await sender.Send(new DeleteCompanyLogoCommand(), ct);
                return TypedResults.NoContent();
            })
            .RequirePermission("company.update");
    }
}
