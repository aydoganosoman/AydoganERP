using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Transport.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.Transport.Queries.ListDrivers;

public class ListDriversQueryHandler : IQueryHandler<ListDriversQuery, IReadOnlyList<DriverDto>>
{
    private readonly IFinanceDbContext _db;

    public ListDriversQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<DriverDto>> Handle(ListDriversQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Drivers.AsNoTracking();
        if (request.ActiveOnly)
        {
            query = query.Where(d => d.IsActive);
        }

        var drivers = await query.OrderBy(d => d.FirstName).ThenBy(d => d.LastName).ToListAsync(cancellationToken);
        return drivers.Select(DriverDto.From).ToList();
    }
}
