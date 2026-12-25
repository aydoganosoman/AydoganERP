using Finance.Application.Features.Invoices.Common;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Despatches.Common;

internal static class DespatchInputMapping
{
    public static DespatchHeader ToHeader(this IDespatchInput input) =>
        new(input.DespatchDate, input.ShipmentDate, input.CustomerId, (input.Party ?? new InvoicePartyInput()).ToDomain(),
            (input.Transport ?? new DespatchTransportInput()).ToDomain(),
            input.DeliveryAddress is { } address
                ? new InvoiceParty(null, null, null, null, address.City, address.District, address.AddressLine, null, null, null)
                : null,
            input.Notes,
            input.DeliveryPostalCode,
            input.DeliveryBranchId,
            input.WarehouseId);

    public static IEnumerable<DespatchLineData> ToLines(this IDespatchInput input) =>
        (input.Lines ?? []).Select(l => l.ToDomain());
}
