using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.SyncDefaultReportTemplates;

public sealed class SyncDefaultReportTemplatesCommandHandler(IReportTemplateBroadcaster broadcaster)
    : ICommandHandler<SyncDefaultReportTemplatesCommand, ReportTemplateSyncResultDto>
{
    public Task<ReportTemplateSyncResultDto> Handle(
        SyncDefaultReportTemplatesCommand request,
        CancellationToken cancellationToken) =>
        broadcaster.SyncDefaultsToAllCompaniesAsync(request.TenantIds, cancellationToken);
}
