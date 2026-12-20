using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Storage;
using BuildingBlocks.Application.Messaging;
using Customers.Application.Abstractions;
using Customers.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Customers.Application.Documents;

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

public sealed record ListCustomerDocumentsQuery(
    Guid CustomerId,
    CustomerDocumentType? DocumentType = null) : IRequest<IReadOnlyList<CustomerDocumentDto>>, ICustomerRequest;

public sealed class ListCustomerDocumentsHandler : IRequestHandler<ListCustomerDocumentsQuery, IReadOnlyList<CustomerDocumentDto>>
{
    private readonly ICustomerDbContext _db;

    public ListCustomerDocumentsHandler(ICustomerDbContext db) => _db = db;

    public async Task<IReadOnlyList<CustomerDocumentDto>> Handle(ListCustomerDocumentsQuery request, CancellationToken cancellationToken)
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

public sealed record UploadCustomerDocumentCommand(
    Guid CustomerId,
    CustomerDocumentType DocumentType,
    string Title,
    string? Description,
    DateOnly? ValidUntil,
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : IRequest<CustomerDocumentDto>, ICustomerRequest;

public sealed class UploadCustomerDocumentHandler : IRequestHandler<UploadCustomerDocumentCommand, CustomerDocumentDto>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<UploadCustomerDocumentHandler> _logger;

    public UploadCustomerDocumentHandler(
        ICustomerDbContext db,
        IFileStorageService storage,
        ILogger<UploadCustomerDocumentHandler> logger)
    {
        _db = db;
        _storage = storage;
        _logger = logger;
    }

    public async Task<CustomerDocumentDto> Handle(UploadCustomerDocumentCommand request, CancellationToken cancellationToken)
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

public sealed record CustomerDocumentDownload(CustomerDocumentDto Meta, FileDownloadResult? File);

public sealed record DownloadCustomerDocumentQuery(Guid CustomerId, Guid DocumentId) : IRequest<CustomerDocumentDownload>, ICustomerRequest;

public sealed class DownloadCustomerDocumentHandler : IRequestHandler<DownloadCustomerDocumentQuery, CustomerDocumentDownload>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;

    public DownloadCustomerDocumentHandler(ICustomerDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<CustomerDocumentDownload> Handle(DownloadCustomerDocumentQuery request, CancellationToken cancellationToken)
    {
        var doc = await _db.Documents.AsNoTracking()
            .FirstOrDefaultAsync(d => d.CustomerId == request.CustomerId && d.Id == request.DocumentId, cancellationToken)
            ?? throw new NotFoundException(nameof(CustomerDocument), request.DocumentId);

        var file = await _storage.DownloadAsync(doc.ObjectKey, cancellationToken);
        return new CustomerDocumentDownload(CustomerDocumentDto.From(doc), file);
    }
}

public sealed record DeleteCustomerDocumentCommand(Guid CustomerId, Guid DocumentId) : IRequest<bool>, ICustomerRequest;

public sealed class DeleteCustomerDocumentHandler : IRequestHandler<DeleteCustomerDocumentCommand, bool>
{
    private readonly ICustomerDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ILogger<DeleteCustomerDocumentHandler> _logger;

    public DeleteCustomerDocumentHandler(
        ICustomerDbContext db,
        IFileStorageService storage,
        ILogger<DeleteCustomerDocumentHandler> logger)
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
