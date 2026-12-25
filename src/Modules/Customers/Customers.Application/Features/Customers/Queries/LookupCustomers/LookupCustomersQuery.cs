using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Queries.LookupCustomers;

public record LookupCustomersQuery(string? Q = null, Guid? Id = null, CustomerType? Type = null)
    : IQuery<IReadOnlyList<CustomerLookupDto>>, ICustomerRequest
{
    public const int MaxResults = 20;
}
