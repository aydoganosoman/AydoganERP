using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;

namespace Customers.Application.Features.Customers.Queries.CheckCustomerCode;

public record CheckCustomerCodeResult(bool Exists, string? ExistingCustomerName);

public record CheckCustomerCodeQuery(string Code, Guid? ExcludeCustomerId = null)
    : IQuery<CheckCustomerCodeResult>, ICustomerRequest;
