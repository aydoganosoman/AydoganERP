using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Application.Features.Documents.Dtos;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Customers.Application.Features.Documents.Commands.UploadCustomerDocument;

public sealed class UploadCustomerDocumentCommandHandler
    : ICommandHandler<UploadCustomerDocumentCommand, CustomerDocumentDto>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadCustomerDocumentCommandHandler> _logger;

    public UploadCustomerDocumentCommandHandler(
        ICustomerDbContext db,
        IFileStorageService storage,
        ILogger<UploadCustomerDocumentCommandHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<CustomerDocumentDto> Handle(
        UploadCustomerDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var customerExists = await _db.Customers.AsNoTracking().AnyAsync(c => c.Id == request.CustomerId, cancellationToken);
        if (!customerExists)
        {
            throw new NotFoundException(nameof(Customer), request.CustomerId);
        }

        var uploadRequest = new FileUploadRequest(
            Area: StorageArea.Customers,
            Content: request.Content,
            FileName: request.FileName,
            ContentType: request.ContentType,
            Length: request.Length,
            SubPath: request.CustomerId.ToString("D"));

        FileValidator.Validate(uploadRequest, FileValidationPresets.Document);

        var stored = await _storage.UploadAsync(uploadRequest, cancellationToken);

        try
        {
            var title = string.IsNullOrWhiteSpace(request.Title)
                ? Path.GetFileNameWithoutExtension(stored.OriginalFileName)
                : request.Title.Trim();

            var doc = new CustomerDocument(
                id: Guid.NewGuid(),
                customerId: request.CustomerId,
                documentType: request.DocumentType,
                title: title,
                description: request.Description,
                validUntil: request.ValidUntil,
                objectKey: stored.ObjectKey,
                originalFileName: stored.OriginalFileName,
                contentType: stored.ContentType,
                sizeBytes: stored.SizeBytes);

            _db.Documents.Add(doc);
            await _db.SaveChangesAsync(cancellationToken);

            return CustomerDocumentDto.From(doc);
        }
        catch
        {
            try
            {
                await _storage.DeleteAsync(stored.ObjectKey, CancellationToken.None);
            }
            catch (Exception cleanupEx)
            {
                _logger.LogWarning(
                    cleanupEx,
                    "Failed compensating MinIO delete for customer document '{ObjectKey}' after DB error.",
                    stored.ObjectKey);
            }

            throw;
        }
    }
}
