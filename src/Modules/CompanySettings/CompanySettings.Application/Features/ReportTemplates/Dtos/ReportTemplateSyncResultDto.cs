namespace CompanySettings.Application.Features.ReportTemplates.Dtos;

public sealed record ReportTemplateSyncResultDto(
    int CompaniesProcessed,
    int TemplatesCreated,
    int TemplatesSkipped);
