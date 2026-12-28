using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Customers.Queries.ListCustomers;

public record ListCustomersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Q = null,
    CustomerType? Type = null,
    CustomerStatus? Status = null,
    Guid? CityId = null,
    string? BalanceStatus = null,
    PartyType? PartyType = null,
    string? SortBy = null,
    bool SortDesc = false) : IQuery<PagedResult<CustomerSummaryDto>>, ICustomerRequest;
