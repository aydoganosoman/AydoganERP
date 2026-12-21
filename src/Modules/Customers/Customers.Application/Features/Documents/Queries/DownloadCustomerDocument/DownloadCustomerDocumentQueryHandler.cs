using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Documents.Queries.DownloadCustomerDocument;

public sealed class DownloadCustomerDocumentQueryHandler
    : IQueryHandler<DownloadCustomerDocumentQuery, CustomerDocumentDownload>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadCustomerDocumentQueryHandler(ICustomerDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<CustomerDocumentDownload> Handle(
        DownloadCustomerDocumentQuery request,
        CancellationToken cancellationToken)
    {
        var doc = await _db.Documents.AsNoTracking()
            .FirstOrDefaultAsync(d => d.CustomerId == request.CustomerId && d.Id == request.DocumentId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerDocument), request.DocumentId);

        var file = await _storage.DownloadAsync(doc.ObjectKey, cancellationToken);
        return new CustomerDocumentDownload(CustomerDocumentDto.From(doc), file);
    }
}
