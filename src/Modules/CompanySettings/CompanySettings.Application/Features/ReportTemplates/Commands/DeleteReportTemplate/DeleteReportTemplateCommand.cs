using BuildingBlocks.Application.Messaging;
using CompanySettings.Application.Abstractions;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.DeleteReportTemplate;

public sealed record DeleteReportTemplateCommand(Guid Id) : ICommand<bool>, ICompanySettingsRequest;
