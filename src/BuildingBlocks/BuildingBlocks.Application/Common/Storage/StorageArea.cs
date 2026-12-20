using BuildingBlocks.Application.Common.Exceptions;

namespace BuildingBlocks.Application.Common.Storage;

/// <summary>
/// Logical folder categories inside a tenant's storage space.
/// </summary>
public enum StorageArea
{
    Products = 0,
    Branding = 1,
    Customers = 2,
    Finance = 3,
    EInvoice = 4,
    Users = 5
}

/// <summary>
/// Builds and validates tenant/company-scoped MinIO object keys.
/// Company-scoped layout: tenants/{tenantId}/companies/{companyId}/{area}/[subPath/]{fileId}{ext}
/// Tenant-scoped layout:  tenants/{tenantId}/users/[subPath/]{fileId}{ext}
/// </summary>
public static class StoragePathBuilder
{
    public const string KeepMarkerFileName = ".keep";

    private static readonly StorageArea[] CompanyAreas =
    [
        StorageArea.Products,
        StorageArea.Branding,
        StorageArea.Customers,
        StorageArea.Finance,
        StorageArea.EInvoice
    ];

    public static bool IsCompanyScoped(StorageArea area) => area != StorageArea.Users;

    public static string AreaSegment(StorageArea area) => area switch
    {
        StorageArea.Products => "products",
        StorageArea.Branding => "branding",
        StorageArea.Customers => "customers",
        StorageArea.Finance => "finance",
        StorageArea.EInvoice => "einvoice",
        StorageArea.Users => "users",
        _ => throw new ArgumentOutOfRangeException(nameof(area), area, "Unsupported storage area.")
    };

    public static string TenantPrefix(Guid tenantId) => $"tenants/{tenantId:D}/";

    public static string CompanyPrefix(Guid tenantId, Guid companyId) =>
        $"tenants/{tenantId:D}/companies/{companyId:D}/";

    public static string BuildObjectKey(
        Guid tenantId,
        Guid? companyId,
        StorageArea area,
        string? subPath,
        string extension,
        Guid? fileId = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        string basePrefix;
        if (IsCompanyScoped(area))
        {
            if (companyId is null || companyId == Guid.Empty)
            {
                throw new InvalidOperationException($"CompanyId is required for storage area '{area}'.");
            }

            basePrefix = $"{CompanyPrefix(tenantId, companyId.Value)}{AreaSegment(area)}";
        }
        else
        {
            basePrefix = $"{TenantPrefix(tenantId)}{AreaSegment(area)}";
        }

        var sanitizedSubPath = SanitizeSubPath(subPath);
        var sanitizedExtension = SanitizeExtension(extension);
        var id = (fileId ?? Guid.NewGuid()).ToString("N");

        return string.IsNullOrEmpty(sanitizedSubPath)
            ? $"{basePrefix}/{id}{sanitizedExtension}"
            : $"{basePrefix}/{sanitizedSubPath}/{id}{sanitizedExtension}";
    }

    /// <summary>
    /// Returns the marker object keys used to materialize a tenant/company folder tree in MinIO.
    /// </summary>
    public static IReadOnlyList<string> BuildFolderMarkerKeys(Guid tenantId, Guid companyId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId cannot be empty.", nameof(tenantId));
        }

        if (companyId == Guid.Empty)
        {
            throw new ArgumentException("CompanyId cannot be empty.", nameof(companyId));
        }

        var keys = new List<string>(CompanyAreas.Length + 1);
        var companyPrefix = CompanyPrefix(tenantId, companyId);
        foreach (var area in CompanyAreas)
        {
            keys.Add($"{companyPrefix}{AreaSegment(area)}/{KeepMarkerFileName}");
        }

        keys.Add($"{TenantPrefix(tenantId)}{AreaSegment(StorageArea.Users)}/{KeepMarkerFileName}");
        return keys;
    }

    /// <summary>
    /// Ensures the requested object key is well-formed and belongs to the active tenant (and company, when company-scoped).
    /// </summary>
    public static void EnsureOwnership(string objectKey, Guid tenantId, Guid? companyId)
    {
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            throw new ArgumentException("Object key cannot be empty.", nameof(objectKey));
        }

        if (objectKey.StartsWith('/') || objectKey.Contains('\\') || objectKey.Contains("..", StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException();
        }

        var tenantPrefix = TenantPrefix(tenantId);
        if (!objectKey.StartsWith(tenantPrefix, StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException();
        }

        var remainder = objectKey[tenantPrefix.Length..];
        if (remainder.StartsWith("companies/", StringComparison.Ordinal))
        {
            if (companyId is null || companyId == Guid.Empty)
            {
                throw new ForbiddenAccessException();
            }

            var companyPrefix = CompanyPrefix(tenantId, companyId.Value);
            if (!objectKey.StartsWith(companyPrefix, StringComparison.Ordinal))
            {
                throw new ForbiddenAccessException();
            }

            return;
        }

        if (!remainder.StartsWith("users/", StringComparison.Ordinal))
        {
            throw new ForbiddenAccessException();
        }
    }

    public static string SanitizeSubPath(string? subPath)
    {
        if (string.IsNullOrWhiteSpace(subPath))
        {
            return string.Empty;
        }

        if (subPath.Contains('\\') || subPath.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("SubPath contains invalid path segments.", nameof(subPath));
        }

        var segments = subPath
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var segment in segments)
        {
            if (segment is "." or ".." || segment.Any(c => !char.IsLetterOrDigit(c) && c is not '-' and not '_'))
            {
                throw new ArgumentException($"SubPath segment '{segment}' contains invalid characters.", nameof(subPath));
            }
        }

        return string.Join('/', segments);
    }

    public static string SanitizeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        var trimmed = extension.Trim().TrimStart('.').ToLowerInvariant();
        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        if (trimmed.Length > 10 || trimmed.Any(c => !char.IsAsciiLetterOrDigit(c)))
        {
            throw new ArgumentException($"File extension '{extension}' is invalid.", nameof(extension));
        }

        return "." + trimmed;
    }
}
