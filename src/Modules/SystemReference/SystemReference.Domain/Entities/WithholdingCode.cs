namespace SystemReference.Domain.Entities;

/// <summary>A GİB withholding (tevkifat) code with the share of the VAT the buyer withholds, in percent (4/10 is 40).</summary>
public class WithholdingCode
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public decimal RatePercent { get; private set; }

    // EF Core constructor
    private WithholdingCode() { }

    public WithholdingCode(string code, string name, decimal ratePercent)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (ratePercent is <= 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(ratePercent));

        Code = code.Trim();
        Name = name.Trim();
        RatePercent = ratePercent;
    }
}
