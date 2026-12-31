using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.SyncDefaultReportTemplates;

public sealed record SyncDefaultReportTemplatesCommand(
    IReadOnlyList<Guid>? TenantIds = null) : ICommand<ReportTemplateSyncResultDto>, IPlatformRequest;
