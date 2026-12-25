using SystemReference.Domain.Entities;
using SystemReference.Domain.Enums;

namespace SystemReference.Infrastructure.Data.Seed;

/// <summary>
/// Major Turkish banks (TCMB EFT codes &amp; common BKM Acquirer IDs) and widely used meal card providers.
/// </summary>
public static class BankSeed
{
    private static readonly (string Code, string Name, string? AcquirerId, string? CardNetwork, BankKind Kind)[] Items =
    [
        ("0010", "Ziraat Bankası", "000010", "Bankkart", BankKind.Bank),
        ("0012", "Halkbank", "000012", "Paraf", BankKind.Bank),
        ("0015", "VakıfBank", "000015", "World", BankKind.Bank),
        ("0032", "TEB", "000032", "Bonus", BankKind.Bank),
        ("0046", "Akbank", "000046", "Axess", BankKind.Bank),
        ("0059", "Şekerbank", "000059", "Bonus", BankKind.Bank),
        ("0062", "Garanti BBVA", "000062", "Bonus", BankKind.Bank),
        ("0064", "İş Bankası", "000064", "Maximum", BankKind.Bank),
        ("0067", "Yapı Kredi", "000067", "World", BankKind.Bank),
        ("0099", "ING Bank", "000099", "Bonus", BankKind.Bank),
        ("0111", "QNB Finansbank", "000111", "CardFinans", BankKind.Bank),
        ("0134", "DenizBank", "000134", "Bonus", BankKind.Bank),
        ("0205", "Kuveyt Türk", "000205", "Sağlam Kart", BankKind.Bank),
        ("0203", "Albaraka Türk", "000203", "World", BankKind.Bank),
        ("0206", "Türkiye Finans", "000206", "Happy Card", BankKind.Bank),
        ("MULTINET", "Multinet", null, "Multinet", BankKind.MealCard),
        ("PLUXEE", "Pluxee (Sodexo)", null, "Pluxee", BankKind.MealCard),
        ("EDENRED", "Edenred (Ticket)", null, "Ticket", BankKind.MealCard),
        ("SETCARD", "Setcard", null, "Setcard", BankKind.MealCard),
        ("METROPOL", "Metropol", null, "Metropol", BankKind.MealCard),
    ];

    public static IEnumerable<Bank> All() =>
        Items.Select((b, i) => new Bank(b.Code, b.Name, b.AcquirerId, b.CardNetwork, b.Kind, (i + 1) * 10));
}
