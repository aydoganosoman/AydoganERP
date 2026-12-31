using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.CreateReportTemplate;

public sealed record CreateReportTemplateCommand(
    string Name,
    ReportDocumentType DocumentType,
    string TemplateJson,
    string? Description = null,
    string? Code = null,
    Guid? BranchId = null,
    int SchemaVersion = 1,
    bool IsDefault = false,
    bool IsActive = true,
    int SortOrder = 0) : ICommand<ReportTemplateDto>, ICompanySettingsRequest;
