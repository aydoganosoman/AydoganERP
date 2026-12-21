using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;

namespace Customers.Application.Features.Customers.Queries.GetNextCustomerCode;

public record GetNextCustomerCodeQuery(string Prefix = "CRI") : IQuery<string>, ICustomerRequest;
