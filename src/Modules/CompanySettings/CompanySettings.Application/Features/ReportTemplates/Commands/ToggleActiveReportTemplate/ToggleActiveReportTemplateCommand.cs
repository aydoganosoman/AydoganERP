using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.ToggleActiveReportTemplate;

public sealed record ToggleActiveReportTemplateCommand(
    Guid Id,
    bool IsActive) : ICommand<ReportTemplateDto>, ICompanySettingsRequest;
