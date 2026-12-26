using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Inventory.Application.Features.StockDocuments.Commands.CompleteStockDocument;
using Inventory.Application.Features.StockDocuments.Queries.GetStockDocument;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Inventory.Endpoints.Endpoints;

public class StockDocumentsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // What another module's issued document did to stock; sourceType is Invoice or Despatch.
        var documents = app.MapGroup("/api/stock-documents")
            .RequireFeature(FeatureKeys.Inventory)
            .WithTags("Inventory - Stock Documents");

        documents.MapGet("/{sourceType}/{sourceId:guid}", async (string sourceType, Guid sourceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetStockDocumentQuery(sourceType, sourceId), ct)))
            .RequireAnyPermission("product.read", "inventory.movements.read", "finance.read")
            .WithSummary("Belge kaynaklı stok durumunu getir")
            .WithDescription("Finans modülünde kesilmiş bir fatura veya irsaliyenin (`sourceType`: `Invoice` veya `Despatch`) stok hareketine dönüşme durumunu döndürür.");

        documents.MapPost("/{sourceType}/{sourceId:guid}/apply", async (string sourceType, Guid sourceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CompleteStockDocumentCommand(sourceType, sourceId), ct)))
            .RequireAnyPermission("product.update", "inventory.movements.create", "finance.update")
            .WithSummary("Bekleyen belge stok hareketini uygula")
            .WithDescription("Henüz stoğa işlenmemiş bir fatura veya irsaliyenin stok etkilerini manuel olarak tamamlar.");
    }
}
