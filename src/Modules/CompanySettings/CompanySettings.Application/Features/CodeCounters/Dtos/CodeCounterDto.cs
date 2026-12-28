using CompanySettings.Contracts.Enums;
using CompanySettings.Domain.Entities;

namespace CompanySettings.Application.Features.CodeCounters.Dtos;

public sealed record CodeCounterDto(
    CodeCounterType CounterType,
    string Prefix,
    int DigitLength,
    long LastNumber,
    bool AutoGenerate,
    string NextCodePreview)
{
    public static CodeCounterDto From(CodeCounter c) =>
        new(c.CounterType, c.Prefix, c.DigitLength, c.LastNumber, c.AutoGenerate,
            CodeCounter.Format(c.Prefix, c.DigitLength, c.LastNumber + 1));

    public static CodeCounterDto DefaultFor(CodeCounterType type)
    {
        var (prefix, digits, last, auto) = CodeCounter.DefaultFor(type);
        return new(type, prefix, digits, last, auto, CodeCounter.Format(prefix, digits, last + 1));
    }
}
