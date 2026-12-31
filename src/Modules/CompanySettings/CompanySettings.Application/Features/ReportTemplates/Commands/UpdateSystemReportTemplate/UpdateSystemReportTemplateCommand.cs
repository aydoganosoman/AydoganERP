using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.UpdateSystemReportTemplate;

public sealed record UpdateSystemReportTemplateCommand(
    Guid Id,
    string Code,
    string Name,
    ReportDocumentType DocumentType,
    string TemplateJson,
    string? Description = null,
    int SchemaVersion = 1,
    bool IsDefaultForType = false,
    bool SeedOnTenantCreate = true,
    bool IsActive = true,
    int SortOrder = 0) : ICommand<SystemReportTemplateDto>, IPlatformRequest;
