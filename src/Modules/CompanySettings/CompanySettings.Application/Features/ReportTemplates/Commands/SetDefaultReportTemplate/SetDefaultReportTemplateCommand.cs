using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.SetDefaultReportTemplate;

public sealed record SetDefaultReportTemplateCommand(Guid Id) : ICommand<ReportTemplateDto>, ICompanySettingsRequest;
