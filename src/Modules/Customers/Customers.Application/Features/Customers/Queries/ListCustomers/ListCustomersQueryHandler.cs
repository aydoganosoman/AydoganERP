using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;

namespace Customers.Application.Features.Customers.Queries.ListCustomers;

public class ListCustomersQueryHandler : IQueryHandler<ListCustomersQuery, PagedResult<CustomerSummaryDto>>
{
    private readonly ICustomerDbContext _db;
    private readonly IPlaceDirectory _places;

    public ListCustomersQueryHandler(ICustomerDbContext db, IPlaceDirectory places)
    {
        _db = db;
        _places = places;
    }

    public async Task<PagedResult<CustomerSummaryDto>> Handle(ListCustomersQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Customers.AsNoTracking().Matching(request.Q).OfType(request.Type);
        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.Code)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CustomerSummaryDto(
                c.Id,
                c.Code,
                c.CustomerName,
                c.Type,
                c.PartyType,
                c.Status,
                c.TaxInfo,
                c.Contact,
                c.Address.CityId,
                null))
            .ToListAsync(cancellationToken);

        var names = await _places.GetPlaceNamesAsync(
            items.Where(i => i.CityId.HasValue).Select(i => i.CityId!.Value),
            cancellationToken);
        items = items.Select(i => i with { CityName = i.CityId is { } id ? names.GetValueOrDefault(id) : null }).ToList();

        return new PagedResult<CustomerSummaryDto>(items, request.Page, request.PageSize, total);
    }
}
