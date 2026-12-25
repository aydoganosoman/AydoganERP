using BuildingBlocks.Application.Messaging;
using Inventory.Application.Abstractions;

namespace Inventory.Application.Features.StockReservations.Commands.ExpireStockReservations;

public record ExpireStockReservationsCommand : ICommand<int>, IInventoryRequest;
