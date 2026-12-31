using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetDefaultReportTemplate;

public sealed record GetDefaultReportTemplateQuery(
    ReportDocumentType DocumentType,
    Guid? BranchId = null) : IQuery<ReportTemplateDto>, ICompanySettingsRequest;
