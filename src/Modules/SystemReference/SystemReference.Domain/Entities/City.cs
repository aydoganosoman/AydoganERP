using System;

namespace SystemReference.Domain.Entities;

public class City
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string PlateCode { get; private set; } = null!;

    // EF Core constructor
    private City() { }

    public City(Guid id, string name, string plateCode)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(plateCode)) throw new ArgumentException("Plate code cannot be empty.", nameof(plateCode));

        Id = id;
        Name = name.Trim();
        PlateCode = plateCode.Trim();
    }
}
