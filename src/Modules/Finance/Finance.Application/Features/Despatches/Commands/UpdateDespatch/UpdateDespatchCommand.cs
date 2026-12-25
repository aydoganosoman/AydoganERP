using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Common;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Application.Features.Invoices.Common;

namespace Finance.Application.Features.Despatches.Commands.UpdateDespatch;

/// <summary>Replaces the header and all lines of a draft.</summary>
public record UpdateDespatchCommand(
    Guid Id,
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId = null,
    InvoicePartyInput? Party = null,
    DespatchTransportInput? Transport = null,
    DespatchAddressInput? DeliveryAddress = null,
    string? Notes = null,
    IReadOnlyList<DespatchLineItem>? Lines = null,
    string? DeliveryPostalCode = null,
    Guid? DeliveryBranchId = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null,
    Guid? WarehouseId = null)
    : ICommand<DespatchDto>, IFinanceRequest, IDespatchInput;
