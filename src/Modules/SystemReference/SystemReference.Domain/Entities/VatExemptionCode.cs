namespace SystemReference.Domain.Entities;

/// <summary>
/// A reason code GİB accepts for a document line without VAT (TaxExemptionReasonCode): the partial and full exemptions,
/// ÖTV and accommodation tax exemptions, special bases and export-registered sales.
/// </summary>
public class VatExemptionCode
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Which of GİB's lists the code is from: Kismi, Tam, Otv, Konaklama, OzelMatrah, IhracKayitli or Diger.</summary>
    public string Group { get; private set; } = null!;

    public int SortOrder { get; private set; }

    // EF Core constructor
    private VatExemptionCode() { }

    public VatExemptionCode(string code, string name, string group, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(group))
            throw new ArgumentException("Group cannot be empty.", nameof(group));

        Code = code.Trim();
        Name = name.Trim();
        Group = group.Trim();
        SortOrder = sortOrder;
    }
}
