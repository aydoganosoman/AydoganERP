using Microsoft.AspNetCore.Builder;

namespace BuildingBlocks.Infrastructure.Idempotency;

public static class IdempotencyHeaders
{
    public const string Key = "Idempotency-Key";
    public const string Replayed = "Idempotency-Replayed";
}

public interface IIdempotencyMetadata
{
    bool Required { get; }
    bool Disabled { get; }
}

internal sealed record IdempotencyMetadata(bool Required, bool Disabled) : IIdempotencyMetadata;

public static class EndpointIdempotencyExtensions
{
    /// <summary>Requires callers of this POST/PATCH endpoint to send a valid Idempotency-Key header.</summary>
    public static TBuilder RequireIdempotencyKey<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new IdempotencyMetadata(Required: true, Disabled: false));

    /// <summary>Excludes a stateless or read-like POST/PATCH endpoint from Idempotency-Key processing.</summary>
    public static TBuilder DisableIdempotency<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new IdempotencyMetadata(Required: false, Disabled: true));
}
