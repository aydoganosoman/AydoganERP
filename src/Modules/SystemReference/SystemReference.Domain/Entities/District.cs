using System;

namespace SystemReference.Domain.Entities;

public class District
{
    public Guid Id { get; private set; }
    public Guid CityId { get; private set; }
    public string Name { get; private set; } = null!;

    // Navigation property
    public City City { get; private set; } = null!;

    // EF Core constructor
    private District() { }

    public District(Guid id, Guid cityId, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty.", nameof(name));

        Id = id;
        CityId = cityId;
        Name = name.Trim();
    }
}
