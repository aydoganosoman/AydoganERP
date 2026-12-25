using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockReservations.Dtos;

namespace Inventory.Application.Features.StockReservations.Commands.ReleaseStockReservation;

public record ReleaseStockReservationCommand(Guid Id, string? Notes = null) : ICommand<StockReservationDto>, IInventoryRequest;
