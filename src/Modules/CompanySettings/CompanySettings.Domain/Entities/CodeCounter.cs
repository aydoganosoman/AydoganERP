using System.Globalization;
using System.Text.RegularExpressions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Domain.Entities;

/// <summary>Company-scoped sequence configuration for Product SKU and Customer codes.</summary>
public partial class CodeCounter : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public CodeCounterType CounterType { get; private set; }
    public string Prefix { get; private set; } = null!;
    public int DigitLength { get; private set; }
    public long LastNumber { get; private set; }
    public bool AutoGenerate { get; private set; }

    private CodeCounter() { }

    public CodeCounter(
        Guid id,
        CodeCounterType counterType,
        string prefix,
        int digitLength = 5,
        long lastNumber = 0,
        bool autoGenerate = true)
    {
        Guard.Against(!Enum.IsDefined(counterType), "Geçersiz sayaç türü.");
        Id = id;
        CounterType = counterType;
        Apply(prefix, digitLength, lastNumber, autoGenerate);
    }

    public void Update(string prefix, int digitLength, long lastNumber, bool autoGenerate) =>
        Apply(prefix, digitLength, lastNumber, autoGenerate);

    public static string NormalizePrefix(string prefix)
    {
        Guard.Against(string.IsNullOrWhiteSpace(prefix), "Ön ek boş olamaz.");
        var normalized = prefix.Trim().ToUpperInvariant();
        Guard.Against(!PrefixPattern().IsMatch(normalized),
            "Ön ek 1-20 karakter olmalı ve yalnızca harf, rakam, '-', '_' veya '/' içerebilir.");
        return normalized;
    }

    public static (string Prefix, int DigitLength, long LastNumber, bool AutoGenerate) DefaultFor(CodeCounterType type) =>
        type switch
        {
            CodeCounterType.Product => ("STK-", 5, 0L, true),
            CodeCounterType.Customer => ("CRI-", 5, 0L, true),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Geçersiz sayaç türü.")
        };

    public static IReadOnlyList<CodeCounter> CreateDefaults() =>
    [
        CreateDefault(CodeCounterType.Product),
        CreateDefault(CodeCounterType.Customer)
    ];

    public static CodeCounter CreateDefault(CodeCounterType type)
    {
        var (prefix, digits, last, auto) = DefaultFor(type);
        return new CodeCounter(Guid.NewGuid(), type, prefix, digits, last, auto);
    }

    public static string Format(string prefix, int digitLength, long number) =>
        $"{prefix}{number.ToString(CultureInfo.InvariantCulture).PadLeft(digitLength, '0')}";

    public static bool TryExtractSequence(string prefix, string code, out long number)
    {
        number = 0;
        if (string.IsNullOrWhiteSpace(prefix) || string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        var normalizedPrefix = prefix.Trim().ToUpperInvariant();
        if (!normalizedCode.StartsWith(normalizedPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = normalizedCode[normalizedPrefix.Length..];
        if (suffix.Length == 0 || !suffix.All(char.IsAsciiDigit))
        {
            return false;
        }

        return long.TryParse(suffix, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }

    private void Apply(string prefix, int digitLength, long lastNumber, bool autoGenerate)
    {
        Prefix = NormalizePrefix(prefix);
        Guard.Against(digitLength is < 1 or > 12, "Hane uzunluğu 1 ile 12 arasında olmalıdır.");
        Guard.Against(lastNumber < 0, "Son sıra numarası negatif olamaz.");

        DigitLength = digitLength;
        LastNumber = lastNumber;
        AutoGenerate = autoGenerate;
    }

    [GeneratedRegex("^[A-Z0-9\\-_./]{1,20}$")]
    private static partial Regex PrefixPattern();
}
