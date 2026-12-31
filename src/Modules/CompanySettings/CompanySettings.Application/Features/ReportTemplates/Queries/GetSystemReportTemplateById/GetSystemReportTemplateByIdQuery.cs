using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Queries.GetSystemReportTemplateById;

public sealed record GetSystemReportTemplateByIdQuery(Guid Id) : IQuery<SystemReportTemplateDto>, IPlatformRequest;
