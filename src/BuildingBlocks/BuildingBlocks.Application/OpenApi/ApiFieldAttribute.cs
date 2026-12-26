using BuildingBlocks.Application.Enums;

namespace BuildingBlocks.Application.OpenApi;

/// <summary>Declares OpenAPI metadata (x-* extensions) for DTO properties exposed by endpoints.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public sealed class ApiFieldAttribute : Attribute
{
    /// <summary>Owning module name when the value originates from another module (e.g. "Finance").</summary>
    public string? SourceModule { get; init; }

    /// <summary>Data freshness relative to the owning module's write store.</summary>
    public DataFreshness Freshness { get; init; } = DataFreshness.Realtime;

    /// <summary>Indicates whether server-side sorting is supported for this field.</summary>
    public bool Sortable { get; init; }

    /// <summary>Indicates whether server-side filtering is supported for this field.</summary>
    public bool Filterable { get; init; }

    /// <summary>Explicit sort key accepted by the list endpoint when it differs from the property name.</summary>
    public string? SortKey { get; init; }
}
