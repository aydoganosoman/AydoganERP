using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.BroadcastSystemReportTemplate;

public sealed class BroadcastSystemReportTemplateCommandHandler(IReportTemplateBroadcaster broadcaster)
    : ICommandHandler<BroadcastSystemReportTemplateCommand, ReportTemplateBroadcastResultDto>
{
    public Task<ReportTemplateBroadcastResultDto> Handle(
        BroadcastSystemReportTemplateCommand request,
        CancellationToken cancellationToken) =>
        broadcaster.BroadcastTemplateAsync(
            request.Id,
            request.TenantIds,
            request.OverwriteExistingSystemCopies,
            cancellationToken);
}
