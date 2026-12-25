using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Documents.Queries.ListCustomerDocuments;

public sealed record ListCustomerDocumentsQuery(
    Guid CustomerId,
    CustomerDocumentType? DocumentType = null) : IQuery<IReadOnlyList<CustomerDocumentDto>>, ICustomerRequest;
