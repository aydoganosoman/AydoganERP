using BuildingBlocks.Application.Messaging;

namespace CompanySettings.Application.Features.ReportTemplates.Commands.DeleteSystemReportTemplate;

public sealed record DeleteSystemReportTemplateCommand(Guid Id) : ICommand<bool>, IPlatformRequest;
