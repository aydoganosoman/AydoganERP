using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Idempotency;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using CompanySettings.Application.Features.ReportTemplates.Commands.BroadcastSystemReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.CloneReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.CreateReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.CreateSystemReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.DeleteReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.DeleteSystemReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.SetDefaultReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.SyncDefaultReportTemplates;
using CompanySettings.Application.Features.ReportTemplates.Commands.ToggleActiveReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.UpdateReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Commands.UpdateSystemReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Queries.GetDefaultReportTemplate;
using CompanySettings.Application.Features.ReportTemplates.Queries.GetReportTemplateById;
using CompanySettings.Application.Features.ReportTemplates.Queries.GetSystemReportTemplateById;
using CompanySettings.Application.Features.ReportTemplates.Queries.ListReportTemplates;
using CompanySettings.Application.Features.ReportTemplates.Queries.ListSystemReportTemplates;
using CompanySettings.Domain.Enums;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CompanySettings.Endpoints.Endpoints;

public sealed class ReportTemplatesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var templates = app.MapGroup("/api/report-templates")
            .WithTags("CompanySettings - Report Templates");

        templates.MapGet("/", async (
                ReportDocumentType? documentType,
                Guid? branchId,
                bool? isActive,
                bool? isSystem,
                string? q,
                bool? includeJson,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListReportTemplatesQuery(documentType, branchId, isActive, isSystem, q, includeJson ?? false),
                ct)))
            .RequirePermission("reports.templates.read")
            .WithSummary("Baskı ve rapor şablonlarını listele")
            .WithDescription("Aktif şirkete ait sistem ve özel baskı/rapor şablonlarını belge türü, şube, aktiflik, kaynak ve arama metnine göre filtreleyerek listeler. `includeJson=true` verilmediği sürece şablon JSON içeriği yanıt boyutunu küçültmek için gönderilmez.");

        templates.MapGet("/default", async (
                ReportDocumentType documentType,
                Guid? branchId,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetDefaultReportTemplateQuery(documentType, branchId), ct)))
            .RequirePermission("reports.templates.read")
            .WithSummary("Varsayılan baskı/rapor şablonunu getir")
            .WithDescription("Belirtilen belge türü ve isteğe bağlı şube için etkin varsayılan şablonu (`templateJson` dahil) çözer: önce şube varsayılanı, yoksa şirket varsayılanı, yoksa ilk aktif tasarım döner.");

        templates.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetReportTemplateByIdQuery(id), ct)))
            .RequirePermission("reports.templates.read")
            .WithSummary("Baskı/rapor şablonu detayını getir")
            .WithDescription("Tekil bir baskı veya rapor şablonunun tüm meta verilerini ve `templateJson` tasarım gövdesini döndürür.");

        templates.MapPost("/", async (CreateReportTemplateCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/report-templates/{created.Id}", created);
        }).RequirePermission("reports.templates.manage")
            .RequireIdempotencyKey()
            .WithSummary("Yeni özel baskı/rapor şablonu oluştur")
            .WithDescription("Aktif şirket veya belirli bir şube için `isSystem: false` olarak yeni bir özel baskı/rapor şablonu kaydeder. `templateJson` boyutu en fazla 1 MB olabilir ve `pageSettings` ile `bands` alanları zorunludur.");

        templates.MapPut("/{id:guid}", async (
                Guid id,
                UpdateReportTemplateCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .RequirePermission("reports.templates.manage")
            .WithSummary("Özel baskı/rapor şablonunu güncelle")
            .WithDescription("Özel bir şablonun adını, açıklamasını, şubesini ve `templateJson` tasarımını günceller; `version` numarasını artırır. Standart sistem şablonları (`isSystem: true`) doğrudan değiştirilemez.");

        templates.MapPost("/{id:guid}/clone", async (
                Guid id,
                CloneReportTemplateRequest? request,
                ISender sender,
                CancellationToken ct) =>
        {
            var cloned = await sender.Send(new CloneReportTemplateCommand(
                id,
                request?.Name,
                request?.Description,
                request?.BranchId,
                request?.SetAsDefault ?? false), ct);
            return TypedResults.Created($"/api/report-templates/{cloned.Id}", cloned);
        }).RequirePermission("reports.templates.manage")
            .RequireIdempotencyKey()
            .WithSummary("Baskı/rapor şablonunu çoğalt")
            .WithDescription("Mevcut bir sistem veya özel şablondan özelleştirilebilir (`isSystem: false`) yeni bir kopya oluşturur ve `templateJson` içindeki `id` ile `name` alanlarını günceller.");

        templates.MapPost("/{id:guid}/set-default", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SetDefaultReportTemplateCommand(id), ct)))
            .RequirePermission("reports.templates.manage")
            .RequireIdempotencyKey()
            .WithSummary("Şablonu varsayılan olarak ayarla")
            .WithDescription("Seçilen aktif şablonu aynı belge türü ve şube/şirket kapsamındaki tek varsayılan tasarım olarak işaretler; önceki varsayılan otomatik kaldırılır.");

        templates.MapPost("/{id:guid}/toggle-active", async (
                Guid id,
                ToggleActiveReportTemplateRequest request,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new ToggleActiveReportTemplateCommand(id, request.IsActive), ct)))
            .RequirePermission("reports.templates.manage")
            .RequireIdempotencyKey()
            .WithSummary("Şablonun aktiflik durumunu değiştir")
            .WithDescription("Şablonu aktif veya pasif duruma alır. Varsayılan tasarım pasife alındığında aynı kapsamdaki başka bir aktif tasarım varsayılan yapılır; ilgili kapsamdaki son aktif tasarım pasife alınamaz.");

        templates.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteReportTemplateCommand(id), ct);
            return TypedResults.NoContent();
        }).RequirePermission("reports.templates.manage")
            .WithSummary("Özel baskı/rapor şablonunu sil")
            .WithDescription("Özel bir şablonu siler; silinen şablon varsayılan ise aynı kapsamdaki sistem şablonu veya diğer bir aktif şablon otomatik varsayılan yapılır. Standart sistem şablonları silinemez.");

        var adminTemplates = app.MapGroup("/api/admin/report-templates")
            .RequireSuperAdmin()
            .WithTags("Admin - Report Templates");

        adminTemplates.MapGet("/", async (
                ReportDocumentType? documentType,
                bool? isActive,
                string? q,
                bool? includeJson,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new ListSystemReportTemplatesQuery(documentType, isActive, q, includeJson ?? false),
                ct)))
            .WithSummary("Sistem rapor şablonu kataloğunu listele")
            .WithDescription("Tüm kiracılara dağıtılabilen küresel standart baskı ve rapor şablonlarını filtreleyerek listeler. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new GetSystemReportTemplateByIdQuery(id), ct)))
            .WithSummary("Sistem rapor şablonu detayını getir")
            .WithDescription("Belirtilen küresel sistem rapor şablonunun tüm alanlarını ve `templateJson` içeriğini döndürür. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapPost("/", async (CreateSystemReportTemplateCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return TypedResults.Created($"/api/admin/report-templates/{created.Id}", created);
        }).RequireIdempotencyKey()
            .WithSummary("Yeni sistem rapor şablonu oluştur")
            .WithDescription("Küresel kataloğa yeni bir standart baskı/rapor şablonu ekler. Şirketlere dağıtmak için `sync-defaults` veya `broadcast` uç noktaları kullanılır. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapPut("/{id:guid}", async (
                Guid id,
                UpdateSystemReportTemplateCommand command,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(command with { Id = id }, ct)))
            .WithSummary("Sistem rapor şablonunu güncelle")
            .WithDescription("Küresel katalogdaki bir standart baskı/rapor şablonunun meta verilerini ve `templateJson` tasarımını günceller. Mevcut kiracı kopyaları yalnızca `broadcast` ile ezilir. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteSystemReportTemplateCommand(id), ct);
            return TypedResults.NoContent();
        }).WithSummary("Sistem rapor şablonunu pasife al")
            .WithDescription("Küresel katalogdaki sistem şablonunu kiracı kopyalarını silmeden pasife alır ve yeni şirketlere otomatik dağıtılmasını durdurur. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapPost("/sync-defaults", async (
                SyncDefaultReportTemplatesRequest? request,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SyncDefaultReportTemplatesCommand(request?.TenantIds), ct)))
            .RequireIdempotencyKey()
            .WithSummary("Varsayılan sistem şablonlarını tüm şirketlere senkronize et")
            .WithDescription("Aktif ve `seedOnTenantCreate: true` olan eksik standart şablonları tüm aktif şirketlere veya seçili kiracılara ekler; mevcut özel tasarımları ve varsayılanları korur. Yalnızca SuperAdmin erişebilir.");

        adminTemplates.MapPost("/{id:guid}/broadcast", async (
                Guid id,
                BroadcastSystemReportTemplateRequest? request,
                ISender sender,
                CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(
                new BroadcastSystemReportTemplateCommand(
                    id,
                    request?.TenantIds,
                    request?.OverwriteExistingSystemCopies ?? false),
                ct)))
            .RequireIdempotencyKey()
            .WithSummary("Sistem şablonunu şirketlere dağıt")
            .WithDescription("Seçilen aktif sistem şablonunu tüm aktif şirketlere veya `tenantIds` ile filtrelenen kiracılara kopyalar. `overwriteExistingSystemCopies: true` verilirse yalnızca `isSystem: true` kopyalar güncellenir. Yalnızca SuperAdmin erişebilir.");
    }
}

public sealed record CloneReportTemplateRequest(
    string? Name = null,
    string? Description = null,
    Guid? BranchId = null,
    bool SetAsDefault = false);

public sealed record ToggleActiveReportTemplateRequest(bool IsActive);

public sealed record SyncDefaultReportTemplatesRequest(IReadOnlyList<Guid>? TenantIds = null);

public sealed record BroadcastSystemReportTemplateRequest(
    IReadOnlyList<Guid>? TenantIds = null,
    bool OverwriteExistingSystemCopies = false);
