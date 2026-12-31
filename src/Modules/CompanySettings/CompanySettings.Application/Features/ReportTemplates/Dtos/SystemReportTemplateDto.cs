using BuildingBlocks.Application.OpenApi;
using CompanySettings.Domain.Entities;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Dtos;

public sealed record SystemReportTemplateDto(
    Guid Id,
    [property: ApiField(Sortable = true, Filterable = true)] string Code,
    [property: ApiField(Sortable = true, Filterable = true)] string Name,
    string? Description,
    [property: ApiField(Sortable = true, Filterable = true)] ReportDocumentType DocumentType,
    string PaperSize,
    decimal WidthMm,
    decimal HeightMm,
    string Orientation,
    int SchemaVersion,
    string? TemplateJson,
    bool IsDefaultForType,
    bool SeedOnTenantCreate,
    [property: ApiField(Filterable = true)] bool IsActive,
    [property: ApiField(Sortable = true)] int SortOrder,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static SystemReportTemplateDto From(SystemReportTemplate entity, bool includeJson) => new(
        entity.Id,
        entity.Code,
        entity.Name,
        entity.Description,
        entity.DocumentType,
        entity.PaperSize,
        entity.WidthMm,
        entity.HeightMm,
        entity.Orientation,
        entity.SchemaVersion,
        includeJson ? entity.TemplateJson : null,
        entity.IsDefaultForType,
        entity.SeedOnTenantCreate,
        entity.IsActive,
        entity.SortOrder,
        entity.CreatedAtUtc,
        entity.UpdatedAtUtc);
}
