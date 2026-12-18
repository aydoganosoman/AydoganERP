using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>The Turkish personal id number (T.C. Kimlik No) and its check digits.</summary>
public static class Tckn
{
    /// <summary>
    /// Eleven digits, the first not zero; the tenth is ((odd-position sum × 7) − even-position sum) mod 10 over the
    /// first nine, and the eleventh is the sum of the first ten mod 10.
    /// </summary>
    public static bool IsValid(string? value)
    {
        if (value is not { Length: 11 } || !value.All(char.IsAsciiDigit) || value[0] == '0')
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        return d[9] == tenth && d.Take(10).Sum() % 10 == d[10];
    }
}

/// <summary>Plates are kept as GİB prints them: upper case, without spaces or dashes ("34ABC123").</summary>
public static class Plate
{
    public static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : new string(value.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
}

/// <summary>A driver the company sends goods with; picked on a despatch to fill its driver fields.</summary>
public class Driver : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;

    /// <summary>The driver's T.C. Kimlik No, printed on every e-despatch they carry.</summary>
    public string IdNumber { get; private set; } = null!;

    public string? Phone { get; private set; }
    public bool IsActive { get; private set; }

    private Driver() { }

    public static Driver Create(string firstName, string lastName, string idNumber, string? phone, bool isActive = true)
    {
        var driver = new Driver { Id = Guid.NewGuid() };
        driver.Update(firstName, lastName, idNumber, phone, isActive);
        return driver;
    }

    public void Update(string firstName, string lastName, string idNumber, string? phone, bool isActive)
    {
        Guard.Against(string.IsNullOrWhiteSpace(firstName), "Şoförün adı gerekli.");
        Guard.Against(string.IsNullOrWhiteSpace(lastName), "Şoförün soyadı gerekli.");
        var id = idNumber?.Trim();
        Guard.Against(!Tckn.IsValid(id), "Şoförün T.C. kimlik numarası geçerli değil.");

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        IdNumber = id!;
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        IsActive = isActive;
    }
}

public enum VehicleKind
{
    /// <summary>A truck or van (çekici / araç).</summary>
    Vehicle = 1,

    /// <summary>A trailer (dorse), printed as the despatch's second plate.</summary>
    Trailer = 2
}

/// <summary>A vehicle or trailer plate the company sends goods with.</summary>
public class Vehicle : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string PlateNumber { get; private set; } = null!;
    public VehicleKind Kind { get; private set; }
    public bool IsActive { get; private set; }

    private Vehicle() { }

    public static Vehicle Create(string plateNumber, VehicleKind kind, bool isActive = true)
    {
        var vehicle = new Vehicle { Id = Guid.NewGuid() };
        vehicle.Update(plateNumber, kind, isActive);
        return vehicle;
    }

    public void Update(string plateNumber, VehicleKind kind, bool isActive)
    {
        var plate = Plate.Normalize(plateNumber);
        Guard.Against(plate is null, "Plaka gerekli.");
        Guard.Against(plate!.Length > 20, "Plaka en fazla 20 karakter olabilir.");
        Guard.Against(!plate.All(char.IsLetterOrDigit), "Plakada yalnızca harf ve rakam olabilir.");
        Guard.Against(!Enum.IsDefined(kind), "Bilinmeyen araç türü.");

        PlateNumber = plate;
        Kind = kind;
        IsActive = isActive;
    }
}
