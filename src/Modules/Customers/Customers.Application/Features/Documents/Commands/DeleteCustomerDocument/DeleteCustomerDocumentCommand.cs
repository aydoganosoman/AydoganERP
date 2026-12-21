using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;

namespace Customers.Application.Features.Documents.Commands.DeleteCustomerDocument;

public sealed record DeleteCustomerDocumentCommand(Guid CustomerId, Guid DocumentId) : ICommand<bool>, ICustomerRequest;
