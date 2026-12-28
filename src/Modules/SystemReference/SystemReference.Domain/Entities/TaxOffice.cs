namespace SystemReference.Domain.Entities;

/// <summary>
/// A GİB tax office. The six-digit code starts with the city's three-digit plate code, so offices are tied to a city by
/// plate code rather than by the city row's id.
/// </summary>
public class TaxOffice
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string CityPlateCode { get; private set; } = null!;
    public string CityName { get; private set; } = null!;

    // EF Core constructor
    private TaxOffice() { }

    public TaxOffice(string code, string name, string cityPlateCode, string cityName)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(cityPlateCode))
            throw new ArgumentException("City plate code cannot be empty.", nameof(cityPlateCode));

        Code = code.Trim();
        Name = name.Trim();
        CityPlateCode = cityPlateCode.Trim();
        CityName = cityName.Trim();
    }

    public void Update(string name, string cityPlateCode, string cityName)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(cityPlateCode))
            throw new ArgumentException("City plate code cannot be empty.", nameof(cityPlateCode));

        Name = name.Trim();
        CityPlateCode = cityPlateCode.Trim();
        CityName = cityName.Trim();
    }
}
