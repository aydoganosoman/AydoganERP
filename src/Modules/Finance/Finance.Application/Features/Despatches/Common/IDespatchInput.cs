using Finance.Application.Features.Invoices.Common;

namespace Finance.Application.Features.Despatches.Common;

/// <summary>The fields shared by create and update.</summary>
public interface IDespatchInput
{
    DateTime DespatchDate { get; }
    DateTime ShipmentDate { get; }
    Guid? CustomerId { get; }
    InvoicePartyInput? Party { get; }
    DespatchTransportInput? Transport { get; }
    DespatchAddressInput? DeliveryAddress { get; }
    string? Notes { get; }
    IReadOnlyList<DespatchLineItem>? Lines { get; }
    string? DeliveryPostalCode { get; }
    Guid? DeliveryBranchId { get; }
    Guid? WarehouseId { get; }
}
