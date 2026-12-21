using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Transport.Queries.ListVehicles;

public record ListVehiclesQuery(bool ActiveOnly = false, VehicleKind? Kind = null)
    : IQuery<IReadOnlyList<VehicleDto>>,
        IFinanceRequest;
