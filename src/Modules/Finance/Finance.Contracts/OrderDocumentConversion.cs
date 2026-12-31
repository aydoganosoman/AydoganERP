namespace Finance.Contracts;

public sealed record OrderConversionParty(
    string Name,
    string? TaxNumber,
    string? TaxOffice = null,
    string? Address = null,
    string? City = null,
    string? District = null,
    string? Email = null,
    string? Phone = null);

public sealed record OrderConversionLine(
    Guid? ProductId,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountRate,
    decimal VatRate,
    Guid? WarehouseId = null);

public sealed record CreateInvoiceFromOrdersInput(
    bool IsPurchase,
    DateTime InvoiceDate,
    Guid? CustomerId,
    OrderConversionParty Party,
    string Currency,
    decimal ExchangeRate,
    Guid? WarehouseId,
    string? OrderNumber,
    DateTime? OrderDate,
    string? Notes,
    IReadOnlyList<OrderConversionLine> Lines);

public sealed record CreateDespatchFromOrdersInput(
    bool IsPurchase,
    DateTime DespatchDate,
    Guid? CustomerId,
    OrderConversionParty Party,
    Guid? WarehouseId,
    string? Notes,
    IReadOnlyList<OrderConversionLine> Lines);

public sealed record CreatedDocumentResult(Guid Id, string? DocumentNumber);

/// <summary>Creates draft invoices or despatches in Finance from one or more approved orders.</summary>
public interface IOrderDocumentConverter
{
    Task<CreatedDocumentResult> CreateDraftInvoiceFromOrdersAsync(
        CreateInvoiceFromOrdersInput input,
        CancellationToken ct = default);

    Task<CreatedDocumentResult> CreateDraftDespatchFromOrdersAsync(
        CreateDespatchFromOrdersInput input,
        CancellationToken ct = default);
}
