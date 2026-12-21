using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Transport.Commands.DeleteVehicle;

public record DeleteVehicleCommand(Guid Id) : ICommand<bool>, IFinanceRequest;
