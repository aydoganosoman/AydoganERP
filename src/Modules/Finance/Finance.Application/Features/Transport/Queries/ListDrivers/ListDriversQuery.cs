using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Dtos;

namespace Finance.Application.Features.Transport.Queries.ListDrivers;

public record ListDriversQuery(bool ActiveOnly = false) : IQuery<IReadOnlyList<DriverDto>>, IFinanceRequest;
