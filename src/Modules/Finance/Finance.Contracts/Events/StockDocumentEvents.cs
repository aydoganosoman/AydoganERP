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
    Guid? WarehouseId = null,
    Guid BranchId = default
);

/// <summary>An issued invoice was cancelled.</summary>
public record InvoiceCancelledIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid InvoiceId,
    string? DocumentNumber,
    DateTime CancelledAt,
    Guid BranchId = default);

/// <summary>An outgoing despatch was issued.</summary>
public record DespatchIssuedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid DespatchId,
    string? DocumentNumber,
    DateTime DespatchedAt,
    IReadOnlyList<DocumentProductLine> Lines,
    Guid? WarehouseId = null,
    Guid BranchId = default
);

/// <summary>A non-official commercial or retail receipt was posted.</summary>
public record CommercialReceiptPostedIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid ReceiptId,
    string? ReceiptNumber,
    bool IsPurchase,
    bool IsReturn,
    DateTime OccurredAt,
    IReadOnlyList<DocumentProductLine> Lines,
    Guid? WarehouseId = null,
    Guid BranchId = default
);

/// <summary>A posted commercial or retail receipt was cancelled.</summary>
public record CommercialReceiptCancelledIntegrationEvent(
    Guid TenantId,
    Guid CompanyId,
    Guid ReceiptId,
    string? ReceiptNumber,
    DateTime CancelledAt,
    Guid BranchId = default
);
