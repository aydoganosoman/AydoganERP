using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.BroadcastSystemReportTemplate;

public sealed record BroadcastSystemReportTemplateCommand(
    Guid Id,
    IReadOnlyList<Guid>? TenantIds = null,
    bool OverwriteExistingSystemCopies = false) : ICommand<ReportTemplateBroadcastResultDto>, IPlatformRequest;
