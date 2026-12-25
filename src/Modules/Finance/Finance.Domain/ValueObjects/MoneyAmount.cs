using BuildingBlocks.Domain.Common;

namespace Finance.Domain.ValueObjects;

/// <summary>
/// Multi-currency monetary amount with exchange rate and normalized TRY equivalent.
/// </summary>
public sealed record MoneyAmount
{
    public decimal Amount { get; }
    public string Currency { get; }
    public decimal ExchangeRate { get; }
    public decimal TryAmount { get; }

    private MoneyAmount(decimal amount, string currency, decimal exchangeRate, decimal tryAmount)
    {
        Amount = amount;
        Currency = currency;
        ExchangeRate = exchangeRate;
        TryAmount = tryAmount;
    }

    public static MoneyAmount Create(decimal amount, string currency, decimal exchangeRate = 1m)
    {
        Guard.Against(amount <= 0, "Tutar sıfırdan büyük olmalı.");
        var normalizedCurrency = CurrencyCodes.Normalize(currency);
        Guard.Against(exchangeRate <= 0, "Döviz kuru pozitif olmalı.");
        Guard.Against(CurrencyCodes.IsLocal(normalizedCurrency) && exchangeRate != 1m, "Türk lirası tutarlarda kur 1 olmalıdır.");

        var roundedAmount = Round2(amount);
        var roundedRate = Math.Round(exchangeRate, 6, MidpointRounding.AwayFromZero);
        var tryAmount = CurrencyCodes.IsLocal(normalizedCurrency)
            ? roundedAmount
            : Round2(roundedAmount * roundedRate);

        return new MoneyAmount(roundedAmount, normalizedCurrency, roundedRate, tryAmount);
    }

    public static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
