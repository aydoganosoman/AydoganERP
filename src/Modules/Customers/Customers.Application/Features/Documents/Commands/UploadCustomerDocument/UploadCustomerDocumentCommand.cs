using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Documents.Commands.UploadCustomerDocument;

public sealed record UploadCustomerDocumentCommand(
    Guid CustomerId,
    CustomerDocumentType DocumentType,
    string Title,
    string? Description,
    DateOnly? ValidUntil,
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : ICommand<CustomerDocumentDto>, ICustomerRequest;
