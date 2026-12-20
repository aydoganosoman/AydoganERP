using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Customers.Domain.Entities;

public enum CustomerDocumentType
{
    PriceList = 0,
    Quotation = 1,
    Contract = 2,
    TaxPlate = 3,
    SignatureCircular = 4,
    Other = 5
}

public class CustomerDocument : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; private set; }
    public CustomerDocumentType DocumentType { get; private set; }
    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateOnly? ValidUntil { get; private set; }
    public string ObjectKey { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private CustomerDocument() { }

    public CustomerDocument(
        Guid id,
        Guid customerId,
        CustomerDocumentType documentType,
        string title,
        string? description,
        DateOnly? validUntil,
        string objectKey,
        string originalFileName,
        string contentType,
        long sizeBytes)
    {
        Guard.Against(id == Guid.Empty, "Belge kimliği boş olamaz.");
        Guard.Against(customerId == Guid.Empty, "Cari kimliği boş olamaz.");
        Guard.Against(!Enum.IsDefined(documentType), "Geçersiz belge türü.");
        Guard.Against(string.IsNullOrWhiteSpace(title), "Belge başlığı boş olamaz.");
        Guard.Against(title.Trim().Length > 200, "Belge başlığı en fazla 200 karakter olabilir.");
        Guard.Against(description is not null && description.Trim().Length > 500, "Açıklama en fazla 500 karakter olabilir.");
        Guard.Against(string.IsNullOrWhiteSpace(objectKey), "Depolama anahtarı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(originalFileName), "Dosya adı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(contentType), "İçerik türü boş olamaz.");
        Guard.Against(sizeBytes <= 0, "Dosya boyutu sıfırdan büyük olmalıdır.");

        Id = id;
        CustomerId = customerId;
        DocumentType = documentType;
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        ValidUntil = validUntil;
        ObjectKey = objectKey.Trim();
        OriginalFileName = originalFileName.Trim();
        ContentType = contentType.Trim();
        SizeBytes = sizeBytes;
        CreatedAt = DateTime.UtcNow;
    }
}
