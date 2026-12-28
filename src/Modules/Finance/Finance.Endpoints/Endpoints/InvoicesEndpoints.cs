using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Commands.CancelInvoice;
using Finance.Application.Features.Invoices.Commands.CreateInvoice;
using Finance.Application.Features.Invoices.Commands.IssueInvoice;
using Finance.Application.Features.Invoices.Commands.UpdateInvoice;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Queries.ExportInvoices;
using Finance.Application.Features.Invoices.Queries.GetInvoiceById;
using Finance.Application.Features.Invoices.Queries.GetNextInvoiceNumber;
using Finance.Application.Features.Invoices.Queries.ListInvoices;
using Finance.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Finance.Domain.Enums;

namespace Finance.Endpoints.Endpoints;

public class InvoicesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/finance/invoices")
            .RequireFeature(FeatureKeys.Finance)
            .WithTags("Finance - Invoices");

        // Filters: invoiceType (or type), from/to (invoice days, both included), q (number, party, tax number),
        // status, eDocumentStatus, documentType, scenario, kind, currency, minTotal/maxTotal, categoryId, folderId and
        // tagIds (comma-separated; any of them).
        group.MapGet("/", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct,
                int page = 1, int pageSize = 20) =>
            TypedResults.Ok(await sender.Send(new ListInvoicesQuery(filter.ToFilter(), page, pageSize), ct)))
            .RequirePermission("finance.read")
            .WithSummary("Faturaları listele")
            .WithDescription("Alış ve satış faturalarını sayfalı olarak listeler. Tür (`invoiceType`/`type`), tarih aralığı (`from`/`to`), arama (`q`), durum, e-belge durumu, senaryo, para birimi, tutar aralığı ve sınıflandırma (kategori/klasör/etiket) ile filtrelenebilir.");

        // The same filters, every matching invoice, as CSV for Excel.
        group.MapGet("/export", async ([AsParameters] InvoiceListParameters filter, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new ExportInvoicesQuery(filter.ToFilter()), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("finance.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "text/csv")
            .WithSummary("Faturaları CSV olarak dışa aktar")
            .WithDescription("Fatura listesiyle aynı filtreleri kullanarak eşleşen tüm faturaları Excel uyumlu UTF-8 CSV dosyası olarak indirir.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetInvoiceByIdQuery(id), ct)))
            .RequirePermission("finance.read")
            .WithSummary("Fatura detayını getir")
            .WithDescription("Kimliği (`id`) verilen faturanın başlık, cari, satır kalemleri, vergiler ve toplam bilgilerini döndürür.");

        // What an outgoing draft would be numbered if issued now; nothing is taken.
        group.MapGet("/next-number", async (ISender sender, CancellationToken ct, InvoiceType invoiceType = InvoiceType.Outgoing,
                EDocumentType documentType = EDocumentType.EInvoice, Guid? seriesId = null, DateTime? invoiceDate = null) =>
            TypedResults.Ok(await sender.Send(new GetNextInvoiceNumberQuery(invoiceType, documentType, seriesId, invoiceDate), ct)))
            .RequirePermission("finance.read")
            .WithSummary("Sıradaki fatura numarasını önizle")
            .WithDescription("Bir taslak giden fatura şimdi kesilirse hangi belge numarasını alacağını hesaplar; sayaçtan numara tüketmez.");

        group.MapPost("/", async (CreateInvoiceCommand command, ISender sender, CancellationToken ct) =>
        {
            var invoice = await sender.Send(command, ct);
            return TypedResults.Created($"/api/finance/invoices/{invoice.Id}", invoice);
        }).RequirePermission("finance.create")
            .WithSummary("Yeni fatura taslağı oluştur")
            .WithDescription("Belirtilen cari, satırlar, para birimi, isteğe bağlı manuel belge numarası (`documentNumber`) ve e-belge bilgileriyle yeni bir taslak alış veya satış faturası oluşturur.");

        group.MapPut("/{id:guid}", async (Guid id, UpdateInvoiceCommand command, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("finance.update")
            .WithSummary("Taslak faturayı güncelle")
            .WithDescription("Henüz kesilmemiş (taslak durumundaki) bir faturanın başlık, serbest belge numarası (`documentNumber`) ve satır kalemlerini günceller.");

        // The body is optional: incoming and manual paper invoices carry a free document number.
        group.MapPost("/{id:guid}/issue", async (Guid id, [FromBody] IssueInvoiceRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new IssueInvoiceCommand(id, body?.DocumentNumber), ct)))
            .RequirePermission("finance.update")
            .WithSummary("Faturayı kes (onayla)")
            .WithDescription("Taslak faturayı kesinleştirir ve belge numarası atayarak cari/stok etkilerini tetikler. Gövde isteğe bağlıdır; alış, iade ve e-belge dışı manuel faturalarda serbest belge numarası (`documentNumber`) taslaktan alınır veya bu çağrıda gönderilebilir.");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new CancelInvoiceCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("finance.update")
            .WithSummary("Faturayı iptal et")
            .WithDescription("Uygun durumdaki bir faturayı iptal durumuna alır ve varsa ilgili yerel etkilerini tersine çevirir.");
    }
}

public record IssueInvoiceRequest(string? DocumentNumber);

/// <summary>The invoice list's query string. <c>type</c> is the older name of <c>invoiceType</c>.</summary>
public record InvoiceListParameters(
    InvoiceType? InvoiceType,
    InvoiceType? Type,
    DateOnly? From,
    DateOnly? To,
    string? Q,
    InvoiceStatus? Status,
    EDocumentFilter? EDocumentStatus,
    EDocumentType? DocumentType,
    InvoiceScenario? Scenario,
    InvoiceKind? Kind,
    string? Currency,
    decimal? MinTotal,
    decimal? MaxTotal,
    Guid? CategoryId,
    Guid? FolderId,
    string? TagIds,
    bool? IsReturn = null,
    Guid? BranchId = null)
{
    public InvoiceListFilter ToFilter() =>
        new(InvoiceType ?? Type, From, To, Q, Status, EDocumentStatus, DocumentType, Scenario, Kind, Currency, MinTotal, MaxTotal,
            CategoryId, FolderId, Classifications.ParseIds(TagIds, "tagIds"), IsReturn, BranchId);
}
