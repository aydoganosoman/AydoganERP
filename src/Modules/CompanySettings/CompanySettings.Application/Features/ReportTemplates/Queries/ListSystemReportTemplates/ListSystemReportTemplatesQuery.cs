using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.ListSystemReportTemplates;

public sealed record ListSystemReportTemplatesQuery(
    ReportDocumentType? DocumentType = null,
    bool? IsActive = null,
    string? Q = null,
    bool IncludeJson = false) : IQuery<IReadOnlyList<SystemReportTemplateDto>>, IPlatformRequest;
