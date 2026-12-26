using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.DocumentSeries.Commands.CreateDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Commands.DeleteDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Commands.SetNextDocumentNumber;
using CompanySettings.Application.Features.DocumentSeries.Commands.UpdateDocumentSeries;
using CompanySettings.Application.Features.DocumentSeries.Queries.ListDocumentSeries;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public class DocumentSeriesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var series = app.MapGroup("/api/company-settings/document-series").WithTags("CompanySettings - Document Series");

        series.MapGet("/", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ListDocumentSeriesQuery(), ct)))
            .RequirePermission("company.read")
            .WithSummary("Belge serilerini listele")
            .WithDescription("Fatura, e-Arşiv, e-İrsaliye ve benzeri belgeler için tanımlanmış numara serilerini ve mevcut sayaç durumlarını listeler.");

        series.MapPost("/", async (CreateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/company-settings/document-series/{created.Id}", created);
        }).RequirePermission("company.update")
            .WithSummary("Yeni belge serisi oluştur")
            .WithDescription("Belge türü, seri öneki, yıl ve varsayılan kullanım tercihleriyle yeni bir numaralandırma serisi tanımlar.");

        series.MapPut("/{id:guid}", async (Guid id, UpdateDocumentSeriesCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update")
            .WithSummary("Belge serisini güncelle")
            .WithDescription("Mevcut bir belge serisinin ad, aktiflik veya varsayılan seri ayarlarını günceller.");

        series.MapPut("/{id:guid}/next-number", async (Guid id, SetNextDocumentNumberCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("company.update")
            .WithSummary("Serinin sıradaki numarasını ayarla")
            .WithDescription("Belirtilen belge serisinin kesilecek bir sonraki belge numarasını (sayaç değerini) günceller. Önceki sistemden geçişlerde sıra eşitlemek için kullanılır.");

        series.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteDocumentSeriesCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("company.update")
            .WithSummary("Belge serisini sil")
            .WithDescription("Kullanılmamış veya artık ihtiyaç duyulmayan belge serisi tanımını kaldırır.");
    }
}
