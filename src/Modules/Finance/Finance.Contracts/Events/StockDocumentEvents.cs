namespace Finance.Contracts.Events;

/// <summary>One product line of a document: the unit the line is in (null or the base unit's code for the base unit) and its quantity.</summary>
public record DocumentProductLine(Guid ProductId, string? UnitCode, decimal Quantity, Guid? WarehouseId = null);

/// <summary>
/// An invoice was issued. Facts only: what that means for stock is the inventory module's decision.
/// </summary>
/// <param name="CoveredByDespatches">The invoice bills despatches, so its goods have already left on them.</param>
public record InvoiceIssuedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid InvoiceId,
    string? DocumentNumber,
    bool Incoming,
    bool IsReturn,
    bool CoveredByDespatches,
    DateTime OccurredAt,
    IReadOnlyList<DocumentProductLine> Lines,
    Guid? WarehouseId = null
);

/// <summary>An issued invoice was cancelled.</summary>
public record InvoiceCancelledIntegrationEvent(Guid TenantId, Guid CompanyId, Guid InvoiceId, string? DocumentNumber, DateTime CancelledAt);

/// <summary>An outgoing despatch was issued.</summary>
public record DespatchIssuedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid DespatchId,
    string? DocumentNumber,
    DateTime DespatchedAt,
    IReadOnlyList<DocumentProductLine> Lines,
    Guid? WarehouseId = null
);
