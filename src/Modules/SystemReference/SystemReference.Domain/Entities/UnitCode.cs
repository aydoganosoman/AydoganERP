namespace SystemReference.Domain.Entities;

/// <summary>A unit of measure as GİB expects it on e-documents: the UN/ECE Recommendation 20 code and its Turkish name.</summary>
public class UnitCode
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Lists the common units first.</summary>
    public int SortOrder { get; private set; }

    // EF Core constructor
    private UnitCode() { }

    public UnitCode(string code, string name, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        SortOrder = sortOrder;
    }
}
