using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Common;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Queries.LookupCustomers;

public class LookupCustomersQueryHandler : IQueryHandler<LookupCustomersQuery, IReadOnlyList<CustomerLookupDto>>
{
    public const string Country = "Türkiye";

    private readonly ICustomerDbContext _db;
    private readonly IPlaceDirectory _places;

    public LookupCustomersQueryHandler(ICustomerDbContext db, IPlaceDirectory places)
    {
        _db = db;
        _places = places;
    }

    public async Task<IReadOnlyList<CustomerLookupDto>> Handle(LookupCustomersQuery request, CancellationToken cancellationToken)
    {
        IQueryable<Customer> query = _db.Customers.AsNoTracking().Include(c => c.Branches).Include(c => c.EInvoiceAliases);
        query = request.Id.HasValue
            ? query.Where(c => c.Id == request.Id.Value)
            : query.Where(c => c.Status == CustomerStatus.Active).Matching(request.Q).OfType(request.Type);

        var customers = await query
            .OrderBy(c => c.CustomerName)
            .ThenBy(c => c.Code)
            .Take(LookupCustomersQuery.MaxResults)
            .ToListAsync(cancellationToken);

        var placeIds = customers
            .SelectMany(c => c.Branches.Select(b => b.Address).Prepend(c.Address))
            .SelectMany(a => new[] { a.CityId, a.DistrictId })
            .Where(id => id.HasValue)
            .Select(id => id!.Value);
        var names = await _places.GetPlaceNamesAsync(placeIds, cancellationToken);
        string? Name(Guid? id) => id is { } value ? names.GetValueOrDefault(value) : null;

        return customers
            .Select(c => new CustomerLookupDto(
                c.Id,
                c.Code,
                c.CustomerName,
                c.Name,
                c.SurName,
                c.Type,
                c.PartyType,
                c.Status,
                c.TaxInfo.TaxNumber,
                c.TaxInfo.TaxOffice,
                c.TaxInfo.TaxOfficeCode,
                c.Address.Line,
                c.Address.Neighborhood,
                c.Address.Street,
                c.Address.BuildingNumber,
                c.Address.DoorNumber,
                c.Address.PostalCode,
                c.Address.CityId,
                Name(c.Address.CityId),
                c.Address.DistrictId,
                Name(c.Address.DistrictId),
                Country,
                c.Contact.Email,
                c.Contact.Phone,
                c.SalesDueDays,
                c.PurchaseDueDays,
                c.EInvoiceAliases.OrderBy(a => a.DocumentKind)
                    .ThenByDescending(a => a.IsDefault)
                    .ThenBy(a => a.Alias)
                    .Select(a => new CustomerLookupAliasDto(a.Alias, a.DocumentKind, a.IsDefault))
                    .ToList(),
                c.Branches.OrderBy(b => b.Name)
                    .Select(b => new CustomerLookupBranchDto(
                        b.Id,
                        b.Name,
                        b.Address.Line,
                        b.Address.Neighborhood,
                        b.Address.Street,
                        b.Address.BuildingNumber,
                        b.Address.DoorNumber,
                        b.Address.PostalCode,
                        b.Address.CityId,
                        Name(b.Address.CityId),
                        b.Address.DistrictId,
                        Name(b.Address.DistrictId),
                        b.Contact.Email,
                        b.Contact.Phone))
                    .ToList(),
                c.PriceListId))
            .ToList();
    }
}
