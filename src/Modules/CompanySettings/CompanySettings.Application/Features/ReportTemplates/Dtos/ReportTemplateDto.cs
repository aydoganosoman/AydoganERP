using BuildingBlocks.Application.OpenApi;
using CompanySettings.Domain.Entities;
using CompanySettings.Domain.Enums;

namespace CompanySettings.Application.Features.ReportTemplates.Dtos;

public sealed record ReportTemplateDto(
    Guid Id,
    [property: ApiField(Filterable = true)] Guid? BranchId,
    string? Code,
    [property: ApiField(Sortable = true, Filterable = true)] string Name,
    string? Description,
    [property: ApiField(Sortable = true, Filterable = true)] ReportDocumentType DocumentType,
    string PaperSize,
    decimal WidthMm,
    decimal HeightMm,
    string Orientation,
    int SchemaVersion,
    string? TemplateJson,
    [property: ApiField(Filterable = true)] bool IsSystem,
    Guid? SourceSystemTemplateId,
    Guid? ClonedFromTemplateId,
    bool IsDefault,
    [property: ApiField(Filterable = true)] bool IsActive,
    [property: ApiField(Sortable = true)] int SortOrder,
    int Version,
    Guid? CreatedByUserId,
    Guid? UpdatedByUserId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static ReportTemplateDto From(ReportTemplate entity, bool includeJson) => new(
        entity.Id,
        entity.BranchId,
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
        entity.IsSystem,
        entity.SourceSystemTemplateId,
        entity.ClonedFromTemplateId,
        entity.IsDefault,
        entity.IsActive,
        entity.SortOrder,
        entity.Version,
        entity.CreatedByUserId,
        entity.UpdatedByUserId,
        entity.CreatedAtUtc,
        entity.UpdatedAtUtc);
}
