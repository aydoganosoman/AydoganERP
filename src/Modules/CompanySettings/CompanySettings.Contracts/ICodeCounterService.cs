using System.Data.Common;
using CompanySettings.Contracts.Enums;

namespace CompanySettings.Contracts;

/// <summary>Snapshot of a company's configurable code counter (Product SKU or Customer code).</summary>
public sealed record CodeCounterConfig(
    CodeCounterType CounterType,
    string Prefix,
    int DigitLength,
    long LastNumber,
    bool AutoGenerate);

/// <summary>Cross-module atomic code counter service owned by CompanySettings.</summary>
public interface ICodeCounterService
{
    Task<CodeCounterConfig> GetConfigAsync(
        CodeCounterType type,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default);

    Task<string> PeekNextCodeAsync(
        CodeCounterType type,
        string? prefixOverride = null,
        long? existingMaxNumber = null,
        DbTransaction? transaction = null,
        CancellationToken cancellationToken = default);

    Task<string> AllocateNextCodeAsync(
        CodeCounterType type,
        DbTransaction transaction,
        CancellationToken cancellationToken = default);

    Task SyncLastNumberIfHigherAsync(
        CodeCounterType type,
        string usedCode,
        DbTransaction transaction,
        CancellationToken cancellationToken = default);
}
