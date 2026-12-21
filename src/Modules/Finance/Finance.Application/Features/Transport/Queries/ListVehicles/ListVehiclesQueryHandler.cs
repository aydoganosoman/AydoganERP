using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Queries.ListVehicles;

public class ListVehiclesQueryHandler : IQueryHandler<ListVehiclesQuery, IReadOnlyList<VehicleDto>>
{
    private readonly IFinanceDbContext _db;

    public ListVehiclesQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<VehicleDto>> Handle(ListVehiclesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Vehicles.AsNoTracking();
        if (request.ActiveOnly)
        {
            query = query.Where(v => v.IsActive);
        }

        if (request.Kind.HasValue)
        {
            query = query.Where(v => v.Kind == request.Kind.Value);
        }

        var vehicles = await query.OrderBy(v => v.Kind).ThenBy(v => v.PlateNumber).ToListAsync(cancellationToken);
        return vehicles.Select(VehicleDto.From).ToList();
    }
}
