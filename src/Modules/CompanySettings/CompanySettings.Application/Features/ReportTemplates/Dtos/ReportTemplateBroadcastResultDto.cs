namespace CompanySettings.Application.Features.ReportTemplates.Dtos;

public sealed record ReportTemplateBroadcastResultDto(
    int CompaniesProcessed,
    int TemplatesCreated,
    int TemplatesUpdated,
    int TemplatesSkipped);
