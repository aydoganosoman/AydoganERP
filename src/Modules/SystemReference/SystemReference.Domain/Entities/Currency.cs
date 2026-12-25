namespace SystemReference.Domain.Entities;

/// <summary>ISO 4217 currency offered across invoices, products, bank accounts, and company settings.</summary>
public class Currency
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Symbol { get; private set; } = null!;

    /// <summary>Lists the common currencies first.</summary>
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Currency() { }

    public Currency(string code, string name, string symbol, int sortOrder, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length != 3)
            throw new ArgumentException("Code must be a 3-letter ISO 4217 code.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(symbol))
            throw new ArgumentException("Symbol cannot be empty.", nameof(symbol));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Symbol = symbol.Trim();
        SortOrder = sortOrder;
        IsActive = isActive;
    }
}
