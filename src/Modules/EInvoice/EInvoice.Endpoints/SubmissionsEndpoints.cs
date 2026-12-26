using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using EInvoice.Abstractions;
using EInvoice.Application.Features.Submissions.Commands.BulkSendInvoices;
using EInvoice.Application.Features.Submissions.Commands.CancelEArchive;
using EInvoice.Application.Features.Submissions.Commands.RefreshDespatchAnswers;
using EInvoice.Application.Features.Submissions.Commands.RefreshSubmission;
using EInvoice.Application.Features.Submissions.Commands.RetrySubmission;
using EInvoice.Application.Features.Submissions.Commands.SendDespatch;
using EInvoice.Application.Features.Submissions.Commands.SendInvoice;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Queries.BulkDocumentPdf;
using EInvoice.Application.Features.Submissions.Queries.FindTaxpayer;
using EInvoice.Application.Features.Submissions.Queries.GetDespatchAnswers;
using EInvoice.Application.Features.Submissions.Queries.GetDocumentPdf;
using EInvoice.Application.Features.Submissions.Queries.GetSubmission;
using EInvoice.Application.Features.Submissions.Queries.ListSubmissions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace EInvoice.Endpoints;

public class SubmissionsEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var invoices = app.MapGroup("/api/einvoice/invoices/{invoiceId:guid}")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Submissions");

        // Sending runs in the background; the answer is the queued submission.
        invoices.MapPost("/send", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendInvoiceCommand(invoiceId), ct);
            return TypedResults.Accepted($"/api/einvoice/invoices/{invoiceId}", submission);
        }).RequirePermission("einvoice.send")
            .WithSummary("Fatura e-belge gönderimini kuyruğa al")
            .WithDescription("Kesilmiş faturayı arka planda entegratöre iletilmek üzere gönderim kuyruğuna ekler ve oluşturulan gönderim kaydını `202 Accepted` ile döndürür.");

        invoices.MapPost("/retry", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RetrySubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.send")
            .WithSummary("Başarısız fatura gönderimini yeniden dene")
            .WithDescription("Hata almış veya başarısız olmuş bir fatura e-belge gönderimini yeniden işlenmek üzere kuyruğa alır.");

        invoices.MapGet("/", async Task<Results<Ok<SubmissionDto>, NoContent>> (Guid invoiceId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(invoiceId), ct) is { } submission
                ? TypedResults.Ok(submission)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read")
            .WithSummary("Faturanın e-belge gönderim durumunu getir")
            .WithDescription("Belirtilen faturaya ait güncel gönderim kaydını ve entegratör durum bilgisini döndürür. Henüz gönderim başlatılmamışsa `204 No Content` döner.");

        invoices.MapPost("/refresh", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshSubmissionCommand(invoiceId), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Fatura gönderim durumunu entegratörden yenile")
            .WithDescription("Entegratörden ilgili faturanın güncel zarf ve GİB durumunu sorgular ve sistemdeki gönderim kaydını günceller.");

        invoices.MapPost("/cancel", async (Guid invoiceId, CancelEArchiveRequest? body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new CancelEArchiveCommand(invoiceId, body?.Reason), ct)))
            .RequirePermission("einvoice.send")
            .WithSummary("E-Arşiv faturasını iptal et")
            .WithDescription("Gönderilmiş e-Arşiv faturasını entegratör üzerinden iptal eder; isteğe bağlı olarak iptal nedeni (`reason`) gönderilebilir.");

        invoices.MapGet("/pdf", async (Guid invoiceId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(invoiceId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf")
            .WithSummary("Gönderilen fatura PDF'ini indir")
            .WithDescription("Entegratöre gönderilmiş faturanın resmi PDF çıktısını (`application/pdf`) döndürür.");

        // E-despatch advices (e-irsaliye) go through the same queue; their submission is keyed by the despatch's id.
        var despatches = app.MapGroup("/api/einvoice/despatches/{despatchId:guid}")
            .RequireFeature(FeatureKeys.EInvoice)
            .WithTags("EInvoice - Submissions");

        despatches.MapPost("/send", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var submission = await sender.Send(new SendDespatchCommand(despatchId), ct);
            return TypedResults.Accepted($"/api/einvoice/despatches/{despatchId}", submission);
        }).RequirePermission("einvoice.send")
            .WithSummary("E-İrsaliye gönderimini kuyruğa al")
            .WithDescription("Kesilmiş irsaliyeyi arka planda entegratöre iletilmek üzere gönderim kuyruğuna ekler ve `202 Accepted` döndürür.");

        despatches.MapPost("/retry", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RetrySubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.send")
            .WithSummary("Başarısız e-irsaliye gönderimini yeniden dene")
            .WithDescription("Hata almış bir e-irsaliye gönderimini yeniden işlenmek üzere kuyruğa alır.");

        despatches.MapGet("/", async Task<Results<Ok<SubmissionDto>, NoContent>> (Guid despatchId, ISender sender, CancellationToken ct) =>
            await sender.Send(new GetSubmissionQuery(despatchId), ct) is { } submission
                ? TypedResults.Ok(submission)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read")
            .WithSummary("E-İrsaliye gönderim durumunu getir")
            .WithDescription("Belirtilen irsaliyeye ait güncel gönderim kaydını döndürür. Henüz gönderim yoksa `204 No Content` döner.");

        despatches.MapPost("/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshSubmissionCommand(despatchId), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("E-İrsaliye gönderim durumunu yenile")
            .WithDescription("Entegratörden ilgili e-irsaliyenin güncel GİB durum bilgisini sorgular ve yerel kaydı günceller.");

        despatches.MapGet("/pdf", async (Guid despatchId, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new GetDocumentPdfQuery(despatchId), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/pdf")
            .WithSummary("Gönderilen e-irsaliye PDF'ini indir")
            .WithDescription("Entegratöre gönderilmiş e-irsaliyenin resmi PDF çıktısını (`application/pdf`) döndürür.");

        // The receiver's answer (irsaliye yanıtı): GET shows what is kept, refresh asks the integrator again.
        despatches.MapGet("/answers", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetDespatchAnswersQuery(despatchId), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("Kayıtlı e-irsaliye yanıtlarını getir")
            .WithDescription("Alıcının e-irsaliyeye verdiği sistemde kayıtlı irsaliye yanıtlarını (receipt advice) listeler.");

        despatches.MapPost("/answers/refresh", async (Guid despatchId, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new RefreshDespatchAnswersCommand(despatchId), ct)))
            .RequirePermission("einvoice.read")
            .WithSummary("E-İrsaliye yanıtlarını entegratörden yenile")
            .WithDescription("Alıcıdan gelen en güncel irsaliye yanıtlarını entegratörden yeniden sorgular ve yerel kaydı günceller.");

        // Selected invoices at once; each is queued or skipped on its own, with the reason.
        app.MapPost("/api/einvoice/invoices/bulk-send", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new BulkSendInvoicesCommand(body.Ids ?? []), ct)))
            .RequirePermission("einvoice.send")
            .WithTags("EInvoice - Submissions")
            .WithSummary("Seçili faturaları toplu gönderime al")
            .WithDescription("Gönderilen fatura kimliklerinin her birini ayrı ayrı değerlendirerek uygun olanları kuyruğa alır, uygun olmayanları nedenleriyle birlikte raporlar.");

        // The PDFs of the selected sent documents (invoices or despatches) in one zip.
        app.MapPost("/api/einvoice/documents/bulk-pdf", async (BulkDocumentsRequest body, ISender sender, CancellationToken ct) =>
        {
            var file = await sender.Send(new BulkDocumentPdfQuery(body.Ids ?? []), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).RequirePermission("einvoice.read")
            .Produces<byte[]>(StatusCodes.Status200OK, contentType: "application/zip")
            .WithTags("EInvoice - Submissions")
            .WithSummary("Seçili belgelerin PDF'lerini ZIP olarak indir")
            .WithDescription("Gönderilmiş fatura veya irsaliyelerin PDF çıktılarını tek bir `application/zip` arşivi içinde birleştirerek döndürür.");

        // from/to are queue days in Turkey's calendar, both included; search matches the number or the receiver;
        // status is one status or several separated by commas (e.g. 6,5 for failed or rejected).
        app.MapGet("/api/einvoice/submissions", async (ISender sender, CancellationToken ct,
                string? status = null, int page = 1, int pageSize = 20, DateOnly? from = null, DateOnly? to = null,
                string? search = null) =>
            TypedResults.Ok(await sender.Send(new ListSubmissionsQuery(ListSubmissionsQuery.ParseStatuses(status), page, pageSize, from,
                to, search), ct)))
            .RequirePermission("einvoice.read")
            .WithTags("EInvoice - Submissions")
            .WithSummary("E-Belge gönderimlerini listele")
            .WithDescription("Kuyruktaki ve tamamlanmış e-fatura/e-irsaliye gönderimlerini sayfalı olarak listeler. `status` (virgülle çoklu seçim, ör. `6,5`), Türkiye takvimine göre `from`/`to` ve `search` ile filtrelenebilir.");

        app.MapGet("/api/einvoice/taxpayers/{taxNumber}", async Task<Results<Ok<TaxpayerInfo>, NoContent>> (string taxNumber, ISender sender, CancellationToken ct) =>
            await sender.Send(new FindTaxpayerQuery(taxNumber), ct) is { } taxpayer
                ? TypedResults.Ok(taxpayer)
                : TypedResults.NoContent())
            .RequirePermission("einvoice.read")
            .WithTags("EInvoice - Submissions")
            .WithSummary("VKN/TCKN ile e-belge mükellefi sorgula")
            .WithDescription("Entegratör üzerinden verilen vergi/kimlik numarasının e-Fatura ve e-İrsaliye mükellefiyetini ve etiketlerini (alias) sorgular. Kayıt yoksa `204 No Content` döner.");
    }
}

public record CancelEArchiveRequest(string? Reason);

public record BulkDocumentsRequest(IReadOnlyList<Guid>? Ids);
