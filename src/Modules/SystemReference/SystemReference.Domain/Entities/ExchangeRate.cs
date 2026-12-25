using System.ComponentModel.DataAnnotations.Schema;
using BuildingBlocks.Domain.Common;

namespace SystemReference.Domain.Entities;

/// <summary>
/// Central bank daily exchange rate bulletin entry (default source: TCMB).
/// Rates are stored per <see cref="Unit"/> (e.g., 100 for JPY) as published.
/// </summary>
public class ExchangeRate
{
    public const string DefaultSource = "TCMB";

    public Guid Id { get; private set; }
    public DateOnly RateDate { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public int Unit { get; private set; }
    public decimal? ForexBuying { get; private set; }
    public decimal? ForexSelling { get; private set; }
    public decimal? BanknoteBuying { get; private set; }
    public decimal? BanknoteSelling { get; private set; }
    public string Source { get; private set; } = DefaultSource;
    public DateTime FetchedAtUtc { get; private set; }

    [NotMapped]
    public decimal? PerUnitForexBuying => DivideByUnit(ForexBuying);

    [NotMapped]
    public decimal? PerUnitForexSelling => DivideByUnit(ForexSelling);

    [NotMapped]
    public decimal? PerUnitBanknoteBuying => DivideByUnit(BanknoteBuying);

    [NotMapped]
    public decimal? PerUnitBanknoteSelling => DivideByUnit(BanknoteSelling);

    private ExchangeRate() { }

    public static ExchangeRate Create(
        DateOnly rateDate,
        string currencyCode,
        int unit,
        decimal? forexBuying,
        decimal? forexSelling,
        decimal? banknoteBuying,
        decimal? banknoteSelling,
        string source = DefaultSource,
        DateTime? fetchedAtUtc = null)
    {
        Guard.Against(rateDate == default, "Kur tarihi geçerli olmalıdır.");
        Guard.Against(unit <= 0, "Döviz birimi (Unit) pozitif olmalıdır.");

        var normalizedCode = CurrencyCodes.Normalize(currencyCode);
        var normalizedSource = string.IsNullOrWhiteSpace(source) ? DefaultSource : source.Trim().ToUpperInvariant();

        ValidateNonNegative(forexBuying, nameof(forexBuying));
        ValidateNonNegative(forexSelling, nameof(forexSelling));
        ValidateNonNegative(banknoteBuying, nameof(banknoteBuying));
        ValidateNonNegative(banknoteSelling, nameof(banknoteSelling));

        return new ExchangeRate
        {
            Id = Guid.NewGuid(),
            RateDate = rateDate,
            CurrencyCode = normalizedCode,
            Unit = unit,
            ForexBuying = Round6(forexBuying),
            ForexSelling = Round6(forexSelling),
            BanknoteBuying = Round6(banknoteBuying),
            BanknoteSelling = Round6(banknoteSelling),
            Source = normalizedSource,
            FetchedAtUtc = fetchedAtUtc.HasValue
                ? DateTime.SpecifyKind(fetchedAtUtc.Value, DateTimeKind.Utc)
                : DateTime.UtcNow
        };
    }

    public void UpdateRates(
        int unit,
        decimal? forexBuying,
        decimal? forexSelling,
        decimal? banknoteBuying,
        decimal? banknoteSelling,
        DateTime fetchedAtUtc)
    {
        Guard.Against(unit <= 0, "Döviz birimi (Unit) pozitif olmalıdır.");
        ValidateNonNegative(forexBuying, nameof(forexBuying));
        ValidateNonNegative(forexSelling, nameof(forexSelling));
        ValidateNonNegative(banknoteBuying, nameof(banknoteBuying));
        ValidateNonNegative(banknoteSelling, nameof(banknoteSelling));

        Unit = unit;
        ForexBuying = Round6(forexBuying);
        ForexSelling = Round6(forexSelling);
        BanknoteBuying = Round6(banknoteBuying);
        BanknoteSelling = Round6(banknoteSelling);
        FetchedAtUtc = DateTime.SpecifyKind(fetchedAtUtc, DateTimeKind.Utc);
    }

    private decimal? DivideByUnit(decimal? value) =>
        value.HasValue && Unit > 0
            ? Math.Round(value.Value / Unit, 6, MidpointRounding.AwayFromZero)
            : null;

    private static decimal? Round6(decimal? value) =>
        value.HasValue ? Math.Round(value.Value, 6, MidpointRounding.AwayFromZero) : null;

    private static void ValidateNonNegative(decimal? value, string field) =>
        Guard.Against(value is < 0m, $"{field} negatif olamaz.");
}
