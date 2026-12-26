using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Classification.Commands.ClassifyDocuments;
using Finance.Application.Features.Classification.Commands.SetDespatchClassification;
using Finance.Application.Features.Classification.Commands.SetInvoiceClassification;
using Finance.Application.Features.Classification.Dtos;
using Finance.Application.Features.Classification.Queries.GetDocumentClassificationOptions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Finance.Endpoints.Endpoints;

public class ClassificationsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invoices = app.MapGroup("/api/finance/invoices")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Classifications");

        // Category, folder and tags: internal, so they change on an issued or cancelled invoice too.
        invoices.MapPut("/{id:guid}/classification", async (Guid id, ClassificationRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetInvoiceClassificationCommand(id, body.CategoryId, body.FolderId, body.TagIds), ct)))
            .RequirePermission("finance.update")
            .WithSummary("Faturanın sınıflandırmasını güncelle")
            .WithDescription("Faturanın iç kategori, klasör ve etiket atamalarını günceller. Yalnızca iç organizasyon amaçlı olduğundan kesilmiş veya iptal edilmiş faturalarda da değiştirilebilir.");

        // Classifies up to 200 selected invoices at once.
        invoices.MapPost("/classify", async (BulkClassificationRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(body.ToCommand(ClassifiedDocumentKind.Invoice), ct)))
            .RequirePermission("finance.update")
            .WithSummary("Faturaları toplu sınıflandır")
            .WithDescription("Tek seferde en fazla 200 faturanın kategori, klasör ve etiketlerini toplu olarak günceller (`setCategory`/`setFolder` ile değiştirme veya temizleme, `addTagIds`/`removeTagIds` ile etiket düzenleme).");

        var despatches = app.MapGroup("/api/finance/despatches")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Classifications");

        despatches.MapPut("/{id:guid}/classification", async (Guid id, ClassificationRequest body, ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDespatchClassificationCommand(id, body.CategoryId, body.FolderId, body.TagIds), ct)))
            .RequirePermission("finance.update")
            .WithSummary("İrsaliyenin sınıflandırmasını güncelle")
            .WithDescription("İrsaliyenin iç kategori, klasör ve etiket atamalarını günceller.");

        despatches.MapPost("/classify", async (BulkClassificationRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(body.ToCommand(ClassifiedDocumentKind.Despatch), ct)))
            .RequirePermission("finance.update")
            .WithSummary("İrsaliyeleri toplu sınıflandır")
            .WithDescription("Seçilen irsaliyelerin kategori, klasör ve etiket atamalarını toplu olarak günceller.");

        // The categories (of groups for documents), folders and tags (of tag groups for documents) offered on invoices and
        // despatches, with their paths, passive ones included.
        app.MapGet("/api/finance/classification-options", async (ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetDocumentClassificationOptionsQuery(), ct)))
            .RequirePermission("finance.read")
            .WithTags("Finance - Classifications")
            .WithSummary("Belge sınıflandırma seçeneklerini getir")
            .WithDescription("Fatura ve irsaliyelerde kullanılabilecek kategori, klasör ve etiketleri tam yollarıyla (pasif olanlar dahil) döndürür.");
    }
}

public record ClassificationRequest(Guid? CategoryId, Guid? FolderId, IReadOnlyList<Guid>? TagIds);

/// <summary>
/// setCategory / setFolder say whether to change them (a null id then clears it); addTagIds and removeTagIds change the
/// tags and keep the rest.
/// </summary>
public record BulkClassificationRequest(
    IReadOnlyList<Guid> Ids,
    bool SetCategory = false,
    Guid? CategoryId = null,
    bool SetFolder = false,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? AddTagIds = null,
    IReadOnlyList<Guid>? RemoveTagIds = null)
{
    public ClassifyDocumentsCommand ToCommand(ClassifiedDocumentKind kind) =>
        new(kind, Ids ?? [], SetCategory, CategoryId, SetFolder, FolderId, AddTagIds, RemoveTagIds);
}
