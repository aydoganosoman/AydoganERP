using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;

namespace Customers.Application.Features.Documents.Queries.DownloadCustomerDocument;

public sealed record DownloadCustomerDocumentQuery(Guid CustomerId, Guid DocumentId)
    : IQuery<CustomerDocumentDownload>, ICustomerRequest;
