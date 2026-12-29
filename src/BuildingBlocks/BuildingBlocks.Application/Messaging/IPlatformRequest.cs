namespace BuildingBlocks.Application.Messaging;

/// <summary>
/// Marker interface for platform-level (SuperAdmin) cross-tenant requests that manage their own
/// per-tenant/company RLS transactions instead of running inside a single caller's
/// <see cref="Common.Behaviours.TenantTransactionBehaviour{TRequest, TResponse}"/>.
/// </summary>
public interface IPlatformRequest;
