using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateReportTemplate;

public sealed record UpdateReportTemplateCommand(
    Guid Id,
    string Name,
    string TemplateJson,
    string? Description = null,
    string? Code = null,
    Guid? BranchId = null,
    int SchemaVersion = 1,
    int SortOrder = 0) : ICommand<ReportTemplateDto>, ICompanySettingsRequest;
