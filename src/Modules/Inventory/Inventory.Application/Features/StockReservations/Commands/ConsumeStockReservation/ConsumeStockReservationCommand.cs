using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.StockReservations.Dtos;

namespace Inventory.Application.Features.StockReservations.Commands.ConsumeStockReservation;

public record ConsumeStockReservationCommand(Guid Id) : ICommand<StockReservationDto>, IInventoryRequest;
