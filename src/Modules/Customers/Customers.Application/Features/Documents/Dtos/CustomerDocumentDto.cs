using Customers.Domain.Entities;
using Customers.Domain.Enums;

namespace Customers.Application.Features.Documents.Dtos;

public sealed record CustomerDocumentDto(
    Guid Id,
    Guid CustomerId,
    CustomerDocumentType DocumentType,
    string Title,
    string? Description,
    DateOnly? ValidUntil,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    DateTime CreatedAt)
{
    public static CustomerDocumentDto From(CustomerDocument d) => new(
        d.Id,
        d.CustomerId,
        d.DocumentType,
        d.Title,
        d.Description,
        d.ValidUntil,
        d.OriginalFileName,
        d.ContentType,
        d.SizeBytes,
        d.CreatedAt);
}
