using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Domain.Enums;
using CompanySettings.Domain.Helpers;

namespace CompanySettings.Domain.Entities;

/// <summary>Tenant/company-scoped report or print template, either a read-only system copy or a customizable design.</summary>
public class ReportTemplate : ICompanyEntity
{
    public const string SystemEditError = "Standart sistem tasarımı doğrudan değiştirilemez; çoğaltarak özel tasarım oluşturabilirsiniz.";
    public const string SystemDeleteError = "Standart sistem tasarımı silinemez; pasife alabilirsiniz.";

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid? BranchId { get; private set; }
    public string? Code { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public ReportDocumentType DocumentType { get; private set; }
    public string PaperSize { get; private set; } = ReportTemplateJsonHelper.DefaultPaperSize;
    public decimal WidthMm { get; private set; } = ReportTemplateJsonHelper.DefaultWidthMm;
    public decimal HeightMm { get; private set; } = ReportTemplateJsonHelper.DefaultHeightMm;
    public string Orientation { get; private set; } = ReportTemplateJsonHelper.DefaultOrientation;
    public int SchemaVersion { get; private set; } = 1;
    public string TemplateJson { get; private set; } = null!;
    public bool IsSystem { get; private set; }
    public Guid? SourceSystemTemplateId { get; private set; }
    public Guid? ClonedFromTemplateId { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }
    public int Version { get; private set; } = 1;
    public Guid? CreatedByUserId { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private ReportTemplate() { }

    public static ReportTemplate CreateCustom(
        Guid id,
        string name,
        string? description,
        string? code,
        ReportDocumentType documentType,
        Guid? branchId,
        string templateJson,
        int schemaVersion,
        bool isDefault,
        bool isActive,
        int sortOrder,
        Guid? actorUserId,
        DateTime nowUtc)
    {
        Guard.Against(id == Guid.Empty, "Şablon kimliği boş olamaz.");
        Guard.Against(isDefault && !isActive, "Pasif bir tasarım varsayılan yapılamaz.");

        var entity = new ReportTemplate
        {
            Id = id,
            DocumentType = documentType,
            IsSystem = false,
            SourceSystemTemplateId = null,
            ClonedFromTemplateId = null,
            IsDefault = isDefault,
            IsActive = isActive,
            Version = 1,
            CreatedByUserId = actorUserId,
            UpdatedByUserId = actorUserId,
            CreatedAtUtc = nowUtc
        };

        entity.ApplyEditableFields(name, description, code, branchId, templateJson, schemaVersion, sortOrder, actorUserId, nowUtc);
        return entity;
    }

    public static ReportTemplate CreateFromSystemTemplate(
        SystemReportTemplate systemTemplate,
        bool isDefault,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(systemTemplate);
        Guard.Against(isDefault && !systemTemplate.IsActive, "Pasif bir tasarım varsayılan yapılamaz.");

        var metadata = ReportTemplateJsonHelper.ValidateAndExtract(systemTemplate.TemplateJson);

        return new ReportTemplate
        {
            Id = Guid.NewGuid(),
            BranchId = null,
            Code = systemTemplate.Code,
            Name = systemTemplate.Name,
            Description = systemTemplate.Description,
            DocumentType = systemTemplate.DocumentType,
            PaperSize = metadata.PaperSize,
            WidthMm = metadata.WidthMm,
            HeightMm = metadata.HeightMm,
            Orientation = metadata.Orientation,
            SchemaVersion = systemTemplate.SchemaVersion,
            TemplateJson = systemTemplate.TemplateJson,
            IsSystem = true,
            SourceSystemTemplateId = systemTemplate.Id,
            ClonedFromTemplateId = null,
            IsDefault = isDefault,
            IsActive = systemTemplate.IsActive,
            SortOrder = systemTemplate.SortOrder,
            Version = 1,
            CreatedByUserId = null,
            UpdatedByUserId = null,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }

    public static ReportTemplate CloneFrom(
        ReportTemplate source,
        Guid newId,
        string name,
        string? description,
        Guid? branchId,
        bool isDefault,
        Guid? actorUserId,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(source);
        Guard.Against(newId == Guid.Empty, "Şablon kimliği boş olamaz.");

        var cleanName = ValidateName(name);
        var rewrittenJson = ReportTemplateJsonHelper.RewriteIdentity(source.TemplateJson, newId, cleanName);

        var entity = new ReportTemplate
        {
            Id = newId,
            DocumentType = source.DocumentType,
            IsSystem = false,
            SourceSystemTemplateId = null,
            ClonedFromTemplateId = source.Id,
            IsDefault = isDefault,
            IsActive = true,
            Version = 1,
            CreatedByUserId = actorUserId,
            UpdatedByUserId = actorUserId,
            CreatedAtUtc = nowUtc
        };

        entity.ApplyEditableFields(
            cleanName,
            description ?? source.Description,
            null,
            branchId,
            rewrittenJson,
            source.SchemaVersion,
            source.SortOrder,
            actorUserId,
            nowUtc);
        return entity;
    }

    public void UpdateCustom(
        string name,
        string? description,
        string? code,
        Guid? branchId,
        string templateJson,
        int schemaVersion,
        int sortOrder,
        Guid? actorUserId,
        DateTime nowUtc)
    {
        Guard.Against(IsSystem, SystemEditError);
        ApplyEditableFields(name, description, code, branchId, templateJson, schemaVersion, sortOrder, actorUserId, nowUtc);
        Version++;
    }

    public void OverwriteFromSystem(SystemReportTemplate systemTemplate, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(systemTemplate);
        Guard.Against(!IsSystem, "Özel tasarım sistem şablonuyla güncellenemez.");

        var metadata = ReportTemplateJsonHelper.ValidateAndExtract(systemTemplate.TemplateJson);

        Code = systemTemplate.Code;
        Name = systemTemplate.Name;
        Description = systemTemplate.Description;
        DocumentType = systemTemplate.DocumentType;
        PaperSize = metadata.PaperSize;
        WidthMm = metadata.WidthMm;
        HeightMm = metadata.HeightMm;
        Orientation = metadata.Orientation;
        SchemaVersion = systemTemplate.SchemaVersion;
        TemplateJson = systemTemplate.TemplateJson;
        SortOrder = systemTemplate.SortOrder;
        IsActive = systemTemplate.IsActive;
        if (!IsActive)
        {
            IsDefault = false;
        }

        Version++;
        UpdatedAtUtc = nowUtc;
    }

    public void SetDefault(bool isDefault, DateTime nowUtc)
    {
        Guard.Against(isDefault && !IsActive, "Pasif bir tasarım varsayılan yapılamaz.");
        IsDefault = isDefault;
        UpdatedAtUtc = nowUtc;
    }

    public void SetActive(bool isActive, DateTime nowUtc)
    {
        IsActive = isActive;
        if (!isActive)
        {
            IsDefault = false;
        }

        UpdatedAtUtc = nowUtc;
    }

    public static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalized = code.Trim().ToUpperInvariant();
        Guard.Against(normalized.Length > 64, "Şablon kodu en fazla 64 karakter olabilir.");
        return normalized;
    }

    private void ApplyEditableFields(
        string name,
        string? description,
        string? code,
        Guid? branchId,
        string templateJson,
        int schemaVersion,
        int sortOrder,
        Guid? actorUserId,
        DateTime nowUtc)
    {
        var cleanName = ValidateName(name);
        var cleanDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Guard.Against(cleanDescription is { Length: > 500 }, "Şablon açıklaması en fazla 500 karakter olabilir.");
        Guard.Against(schemaVersion < 1, "Şablon şema sürümü en az 1 olmalıdır.");

        var metadata = ReportTemplateJsonHelper.ValidateAndExtract(templateJson);

        Name = cleanName;
        Description = cleanDescription;
        Code = NormalizeCode(code);
        BranchId = branchId;
        PaperSize = metadata.PaperSize;
        WidthMm = metadata.WidthMm;
        HeightMm = metadata.HeightMm;
        Orientation = metadata.Orientation;
        SchemaVersion = schemaVersion;
        TemplateJson = templateJson;
        SortOrder = sortOrder;
        UpdatedByUserId = actorUserId;
        UpdatedAtUtc = nowUtc;
    }

    private static string ValidateName(string name)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), "Şablon adı boş olamaz.");
        var cleanName = name.Trim();
        Guard.Against(cleanName.Length > 150, "Şablon adı en fazla 150 karakter olabilir.");
        return cleanName;
    }
}
