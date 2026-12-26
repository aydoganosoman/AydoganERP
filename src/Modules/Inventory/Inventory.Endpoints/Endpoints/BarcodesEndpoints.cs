using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.Barcodes.Commands.GenerateBarcode;
using Inventory.Application.Features.Barcodes.Common;
using Inventory.Barcodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Inventory.Barcodes.Enums;

namespace Inventory.Endpoints.Endpoints;

public class BarcodesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var barcodes = app.MapGroup("/api/barcodes")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Barcodes");

        // Takes the next free barcode of a kind, e.g. POST /api/barcodes/next?type=Ean13.
        barcodes.MapPost("/next", async (BarcodeType type, string? prefix, int? cartonIndicator, string? fromEan13, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GenerateBarcodeCommand(type, prefix, cartonIndicator ?? 1, fromEan13), ct)))
            .RequireAnyPermission("product.create", "product.update")
            .WithSummary("Sıradaki benzersiz barkodu üret")
            .WithDescription("İstenen barkod türü (`type`, ör. `Ean13`), önek ve koli göstergesine göre boşta olan bir sonraki barkodu tahsis eder.");

        // The barcode as an SVG picture, for labels and previews.
        barcodes.MapGet("/render", (BarcodeType type, string value, bool? showText, int? moduleWidth, int? height) =>
        {
            var problem = BarcodeKinds.Problem(BarcodeKinds.ToSymbology(type), value);
            if (problem is not null)
                return Results.Problem(problem, statusCode: StatusCodes.Status400BadRequest);

            var options = new BarcodeRenderOptions(
                ModuleWidth: Math.Clamp(moduleWidth ?? 2, 1, 6),
                Height: Math.Clamp(height ?? 80, 20, 400),
                ShowText: showText ?? true
            );
            return Results.Content(BarcodeRenderer.RenderSvg(type, value, options), "image/svg+xml");
        }).RequirePermission("product.read")
            .Produces<string>(StatusCodes.Status200OK, contentType: "image/svg+xml")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .WithSummary("Barkodu SVG görseli olarak oluştur")
            .WithDescription("Etiket basımı ve önizleme için verilen barkod değerini (`value`) ve türü (`type`) doğrulayarak `image/svg+xml` çıktısı üretir. Geçersiz barkodda `400 Bad Request` döner.");
    }
}
