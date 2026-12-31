using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.ListReportTemplates;

public sealed record ListReportTemplatesQuery(
    ReportDocumentType? DocumentType = null,
    Guid? BranchId = null,
    bool? IsActive = null,
    bool? IsSystem = null,
    string? Q = null,
    bool IncludeJson = false) : IQuery<IReadOnlyList<ReportTemplateDto>>, ICompanySettingsRequest;
