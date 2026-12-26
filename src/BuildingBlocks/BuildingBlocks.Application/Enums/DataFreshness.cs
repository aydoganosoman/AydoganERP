namespace BuildingBlocks.Application.Enums;

/// <summary>Indicates how fresh an API response field is relative to the owning module's write state.</summary>
public enum DataFreshness
{
    /// <summary>Read directly from the authoritative write store.</summary>
    Realtime = 0,

    /// <summary>Served from an eventually consistent read model or snapshot projection.</summary>
    Eventual = 1
}
