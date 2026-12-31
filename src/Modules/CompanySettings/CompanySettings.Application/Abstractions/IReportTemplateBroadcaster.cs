using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Abstractions;

public interface IReportTemplateBroadcaster
{
    Task<ReportTemplateSyncResultDto> SyncDefaultsToAllCompaniesAsync(
        IReadOnlyList<Guid>? tenantIds,
        CancellationToken cancellationToken = default);

    Task<ReportTemplateBroadcastResultDto> BroadcastTemplateAsync(
        Guid systemTemplateId,
        IReadOnlyList<Guid>? tenantIds,
        bool overwriteExistingSystemCopies,
        CancellationToken cancellationToken = default);
}
