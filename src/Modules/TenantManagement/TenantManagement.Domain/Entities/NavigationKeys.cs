using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;

namespace TenantManagement.Domain.Entities;

/// <summary>Shared key and text rules for the global navigation catalog.</summary>
public static partial class NavigationKeys
{
    public const int MaxKeyLength = 64;
    public const int MaxNameLength = 100;
    public const int MaxIconLength = 60;
    public const int MaxRouteLength = 200;
    public const int MaxPermissionLength = 100;
    public const int MaxFeatureKeyLength = 100;

    public static string Normalize(string key, string label)
    {
        Guard.Against(string.IsNullOrWhiteSpace(key), $"{label} anahtarı boş olamaz.");
        var normalized = key.Trim().ToLowerInvariant();
        Guard.Against(!KeyPattern().IsMatch(normalized),
            $"{label} anahtarı 1-{MaxKeyLength} karakter olmalı; yalnızca küçük harf, rakam, '.', '-' veya '_' içerebilir.");
        return normalized;
    }

    public static string RequireName(string name, string label)
    {
        Guard.Against(string.IsNullOrWhiteSpace(name), $"{label} adı boş olamaz.");
        var trimmed = name.Trim();
        Guard.Against(trimmed.Length > MaxNameLength, $"{label} adı en fazla {MaxNameLength} karakter olabilir.");
        return trimmed;
    }

    public static string? Clean(string? value, int maxLength, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        Guard.Against(trimmed.Length > maxLength, $"{label} en fazla {maxLength} karakter olabilir.");
        return trimmed;
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,63}$")]
    private static partial Regex KeyPattern();
}
