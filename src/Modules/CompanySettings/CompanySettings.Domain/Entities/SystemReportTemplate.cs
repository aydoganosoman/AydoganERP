using BuildingBlocks.Domain.Common;
using CompanySettings.Domain.Enums;
using CompanySettings.Domain.Helpers;

namespace CompanySettings.Domain.Entities;

/// <summary>Global master catalog of standard report and print templates (not tenant-scoped).</summary>
public class SystemReportTemplate
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public ReportDocumentType DocumentType { get; private set; }
    public string PaperSize { get; private set; } = ReportTemplateJsonHelper.DefaultPaperSize;
    public decimal WidthMm { get; private set; } = ReportTemplateJsonHelper.DefaultWidthMm;
    public decimal HeightMm { get; private set; } = ReportTemplateJsonHelper.DefaultHeightMm;
    public string Orientation { get; private set; } = ReportTemplateJsonHelper.DefaultOrientation;
    public int SchemaVersion { get; private set; } = 1;
    public string TemplateJson { get; private set; } = null!;
    public bool IsDefaultForType { get; private set; }
    public bool SeedOnTenantCreate { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private SystemReportTemplate() { }

    public SystemReportTemplate(
        Guid id,
        string code,
        string name,
        string? description,
        ReportDocumentType documentType,
        string templateJson,
        int schemaVersion,
        bool isDefaultForType,
        bool seedOnTenantCreate,
        bool isActive,
        int sortOrder,
        DateTime nowUtc)
    {
        Guard.Against(id == Guid.Empty, "Sistem şablon kimliği boş olamaz.");
        Id = id;
        CreatedAtUtc = nowUtc;
        Apply(code, name, description, documentType, templateJson, schemaVersion, isDefaultForType, seedOnTenantCreate, isActive, sortOrder, nowUtc);
    }

    public static SystemReportTemplate Create(
        Guid id,
        string code,
        string name,
        string? description,
        ReportDocumentType documentType,
        string templateJson,
        int schemaVersion = 1,
        bool isDefaultForType = false,
        bool seedOnTenantCreate = true,
        bool isActive = true,
        int sortOrder = 0,
        DateTime? nowUtc = null)
    {
        var timestamp = nowUtc ?? DateTime.UtcNow;
        return new SystemReportTemplate(
            id,
            code,
            name,
            description,
            documentType,
            templateJson,
            schemaVersion,
            isDefaultForType,
            seedOnTenantCreate,
            isActive,
            sortOrder,
            timestamp);
    }

    public static string NormalizeCode(string code)
    {
        Guard.Against(string.IsNullOrWhiteSpace(code), "Şablon kodu boş olamaz.");
        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > 64, "Şablon kodu en fazla 64 karakter olabilir.");
        return normalized;
    }

    public void Update(
        string code,
        string name,
        string? description,
        ReportDocumentType documentType,
        string templateJson,
        int schemaVersion,
        bool isDefaultForType,
        bool seedOnTenantCreate,
        bool isActive,
        int sortOrder,
        DateTime nowUtc) =>
        Apply(code, name, description, documentType, templateJson, schemaVersion, isDefaultForType, seedOnTenantCreate, isActive, sortOrder, nowUtc);

    public void Deactivate(DateTime nowUtc)
    {
        IsActive = false;
        IsDefaultForType = false;
        UpdatedAtUtc = nowUtc;
    }

    private void Apply(
        string code,
        string name,
        string? description,
        ReportDocumentType documentType,
        string templateJson,
        int schemaVersion,
        bool isDefaultForType,
        bool seedOnTenantCreate,
        bool isActive,
        int sortOrder,
        DateTime nowUtc)
    {
        Code = NormalizeCode(code);
        Guard.Against(string.IsNullOrWhiteSpace(name), "Şablon adı boş olamaz.");
        var cleanName = name.Trim();
        Guard.Against(cleanName.Length > 150, "Şablon adı en fazla 150 karakter olabilir.");

        var cleanDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Guard.Against(cleanDescription is { Length: > 500 }, "Şablon açıklaması en fazla 500 karakter olabilir.");
        Guard.Against(schemaVersion < 1, "Şablon şema sürümü en az 1 olmalıdır.");
        Guard.Against(isDefaultForType && !isActive, "Pasif bir sistem şablonu belge türü için varsayılan yapılamaz.");

        var metadata = ReportTemplateJsonHelper.ValidateAndExtract(templateJson);

        Name = cleanName;
        Description = cleanDescription;
        DocumentType = documentType;
        PaperSize = metadata.PaperSize;
        WidthMm = metadata.WidthMm;
        HeightMm = metadata.HeightMm;
        Orientation = metadata.Orientation;
        SchemaVersion = schemaVersion;
        TemplateJson = templateJson;
        IsDefaultForType = isDefaultForType;
        SeedOnTenantCreate = seedOnTenantCreate;
        IsActive = isActive;
        SortOrder = sortOrder;
        UpdatedAtUtc = nowUtc;
    }
}
