using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetReportTemplateById;

public sealed record GetReportTemplateByIdQuery(Guid Id) : IQuery<ReportTemplateDto>, ICompanySettingsRequest;
