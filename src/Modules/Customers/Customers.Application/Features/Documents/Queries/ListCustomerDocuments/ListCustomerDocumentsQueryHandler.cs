using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Documents.Queries.ListCustomerDocuments;

public sealed class ListCustomerDocumentsQueryHandler
    : IQueryHandler<ListCustomerDocumentsQuery, IReadOnlyList<CustomerDocumentDto>>
{
    private readonly ICustomerDbContext _db;

    public ListCustomerDocumentsQueryHandler(ICustomerDbContext db) => _db = db;

    public async Task<IReadOnlyList<CustomerDocumentDto>> Handle(
        ListCustomerDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        var customerExists = await _db.Customers.AsNoTracking().AnyAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (!customerExists)
        {
            throw new NotFoundException(nameof(Customer), request.CustomerId);
        }

        var query = _db.Documents.AsNoTracking().Where(d => d.CustomerId == request.CustomerId);
        if (request.DocumentType is { } type)
        {
            query = query.Where(d => d.DocumentType == type);
        }

        var docs = await query
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);

        return docs.Select(CustomerDocumentDto.From).ToList();
    }
}
