using CompanySettings.Contracts.Enums;

namespace CompanySettings.Application.Features.CodeCounters.Commands.UpsertCodeCounters;

public sealed record UpsertCodeCounterItem(
    CodeCounterType CounterType,
    string Prefix,
    int DigitLength = 5,
    long LastNumber = 0,
    bool AutoGenerate = true);
