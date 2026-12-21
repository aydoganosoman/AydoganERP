using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;

namespace Customers.Application.Features.Customers.Commands.ChangeCustomerStatus;

public record ChangeCustomerStatusCommand(Guid Id, CustomerStatus Status) : ICommand<bool>, ICustomerRequest;
