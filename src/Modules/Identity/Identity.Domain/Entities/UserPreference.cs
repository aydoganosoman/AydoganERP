using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;

namespace Identity.Domain.Entities;

public partial class UserPreference
{
    public const int MaxKeyLength = 120;
    public const int MaxValueBytes = 64 * 1024;

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? CompanyId { get; private set; }
    public string Key { get; private set; } = null!;
    public string Value { get; private set; } = null!;
    public DateTime UpdatedAt { get; private set; }

    // EF Core Constructor
    private UserPreference() { }

    public static UserPreference Create(Guid tenantId, Guid userId, Guid? companyId, string key, string jsonValue)
    {
        Guard.Against(tenantId == Guid.Empty, "Kiracı kimliği boş olamaz.");
        Guard.Against(userId == Guid.Empty, "Kullanıcı kimliği boş olamaz.");
        Guard.Against(companyId.HasValue && companyId.Value == Guid.Empty, "Firma kimliği boş olamaz.");

        var normalizedKey = NormalizeAndValidateKey(key);
        var validatedJson = ValidateJsonValue(jsonValue);

        return new UserPreference
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            CompanyId = companyId,
            Key = normalizedKey,
            Value = validatedJson,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void UpdateValue(string jsonValue)
    {
        Value = ValidateJsonValue(jsonValue);
        UpdatedAt = DateTime.UtcNow;
    }

    public static bool IsValidKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var trimmed = key.Trim();
        return trimmed.Length <= MaxKeyLength && KeyPattern().IsMatch(trimmed);
    }

    public static string NormalizeAndValidateKey(string key)
    {
        Guard.Against(string.IsNullOrWhiteSpace(key), "Tercih anahtarı boş olamaz.");

        var trimmed = key.Trim();
        Guard.Against(trimmed.Length > MaxKeyLength, $"Tercih anahtarı en fazla {MaxKeyLength} karakter olabilir.");
        Guard.Against(!KeyPattern().IsMatch(trimmed), "Tercih anahtarı yalnızca harf, rakam, nokta, tire ve alt çizgi içerebilir.");

        return trimmed;
    }

    public static bool IsValidJsonValue(string? jsonValue, out string error)
    {
        if (string.IsNullOrWhiteSpace(jsonValue))
        {
            error = "Tercih değeri boş olamaz.";
            return false;
        }

        var trimmed = jsonValue.Trim();
        if (Encoding.UTF8.GetByteCount(trimmed) > MaxValueBytes)
        {
            error = "Tercih değeri 64 KB sınırını aşamaz.";
            return false;
        }

        try
        {
            using var _ = JsonDocument.Parse(trimmed);
            error = string.Empty;
            return true;
        }
        catch (JsonException)
        {
            error = "Tercih değeri geçerli bir JSON olmalıdır.";
            return false;
        }
    }

    private static string ValidateJsonValue(string jsonValue)
    {
        Guard.Against(!IsValidJsonValue(jsonValue, out var error), error);
        return jsonValue.Trim();
    }

    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex KeyPattern();
}
