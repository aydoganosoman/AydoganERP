using BuildingBlocks.Application.Enums;
using BuildingBlocks.Application.OpenApi;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Orders.Contracts;

namespace Finance.Application.Features.Despatches.Dtos;

public record DespatchDto(
    Guid Id,
    string? DocumentNumber,
    DespatchStatus Status,
    Guid? Ettn,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    InvoicePartyDto Party,
    DespatchTransportDto Transport,
    DespatchAddressInput? DeliveryAddress,
    string? Notes,
    IReadOnlyList<DespatchLineDto> Lines,
    IReadOnlyList<string> IssueProblems,
    string? DeliveryPostalCode,
    Guid? DeliveryBranchId,
    Guid? InvoiceId,
    string? InvoiceNumber,
    Guid? CategoryId,
    Guid? FolderId,
    IReadOnlyList<Guid> TagIds,
    Guid? WarehouseId = null,
    [property: ApiField(SourceModule = "Orders", Freshness = DataFreshness.Realtime)]
    IReadOnlyList<LinkedOrderSummary>? LinkedOrders = null)
{
    public static DespatchDto From(
        Despatch d,
        string? invoiceNumber = null,
        IReadOnlyList<LinkedOrderSummary>? linkedOrders = null)
    {
        var t = d.Transport;
        return new DespatchDto(d.Id, d.DocumentNumber, d.Status, d.Ettn, d.DespatchDate, d.ShipmentDate, d.CustomerId,
            InvoicePartyDto.From(d.Party),
            new DespatchTransportDto(t.CarrierTaxNumber, t.CarrierName, t.DriverName, t.DriverSurname, t.DriverIdNumber,
                t.VehiclePlate, t.TrailerPlate, t.CarrierCity, t.CarrierDistrict),
            d.DeliveryCity is null && d.DeliveryAddressLine is null
                ? null
                : new DespatchAddressInput(d.DeliveryCity, d.DeliveryDistrict, d.DeliveryAddressLine),
            d.Notes,
            d.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new DespatchLineDto(l.Id, l.LineNumber, l.ProductId, l.ProductCode, l.Description, l.UnitCode,
                    l.Quantity, l.UnitPrice, l.Amount, l.Barcode, l.WarehouseId))
                .ToList(),
            d.Status == DespatchStatus.Draft ? d.GetIssueProblems() : [],
            d.DeliveryPostalCode,
            d.DeliveryBranchId,
            d.InvoiceId,
            invoiceNumber,
            d.CategoryId,
            d.FolderId,
            d.TagIds.ToList(),
            d.WarehouseId,
            linkedOrders);
    }
}
