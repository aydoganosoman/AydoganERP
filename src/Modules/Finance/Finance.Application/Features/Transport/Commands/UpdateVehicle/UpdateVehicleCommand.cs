using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Common;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Transport.Commands.UpdateVehicle;

public record UpdateVehicleCommand(Guid Id, string PlateNumber, VehicleKind Kind = VehicleKind.Vehicle, bool IsActive = true)
    : ICommand<VehicleDto>,
        IFinanceRequest,
        IVehicleInput;
