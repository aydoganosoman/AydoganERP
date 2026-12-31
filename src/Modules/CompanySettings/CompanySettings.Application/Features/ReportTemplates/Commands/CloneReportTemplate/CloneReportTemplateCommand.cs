using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CloneReportTemplate;

public sealed record CloneReportTemplateCommand(
    Guid Id,
    string? Name = null,
    string? Description = null,
    Guid? BranchId = null,
    bool SetAsDefault = false) : ICommand<ReportTemplateDto>, ICompanySettingsRequest;
