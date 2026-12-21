using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Customers.Application.Features.Documents.Commands.DeleteCustomerDocument;

public sealed class DeleteCustomerDocumentCommandHandler : ICommandHandler<DeleteCustomerDocumentCommand, bool>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteCustomerDocumentCommandHandler> _logger;

    public DeleteCustomerDocumentCommandHandler(
        ICustomerDbContext db,
        IFileStorageService storage,
        ILogger<DeleteCustomerDocumentCommandHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteCustomerDocumentCommand request, CancellationToken cancellationToken)
    {
        var doc = await _db.Documents
            .FirstOrDefaultAsync(d => d.CustomerId == request.CustomerId && d.Id == request.DocumentId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerDocument), request.DocumentId);

        var objectKey = doc.ObjectKey;
        _db.Documents.Remove(doc);
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _storage.DeleteAsync(objectKey, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Direct MinIO delete failed for customer document '{ObjectKey}'; scheduling retry.", objectKey);
            await _storage.ScheduleDeleteAsync(objectKey, cancellationToken);
        }

        return true;
    }
}
