using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public class ProductImage : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid ProductId { get; private set; }
    public string ObjectKey { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public bool IsPrimary { get; private set; }
    public int SortOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ProductImage() { }

    public ProductImage(
        Guid id,
        Guid productId,
        string objectKey,
        string originalFileName,
        string contentType,
        long sizeBytes,
        bool isPrimary,
        int sortOrder)
    {
        Guard.Against(id == Guid.Empty, "Görsel kimliği boş olamaz.");
        Guard.Against(productId == Guid.Empty, "Ürün kimliği boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(objectKey), "Depolama anahtarı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(originalFileName), "Dosya adı boş olamaz.");
        Guard.Against(string.IsNullOrWhiteSpace(contentType), "İçerik türü boş olamaz.");
        Guard.Against(sizeBytes <= 0, "Dosya boyutu sıfırdan büyük olmalıdır.");

        Id = id;
        ProductId = productId;
        ObjectKey = objectKey.Trim();
        OriginalFileName = originalFileName.Trim();
        ContentType = contentType.Trim();
        SizeBytes = sizeBytes;
        IsPrimary = isPrimary;
        SortOrder = sortOrder;
        CreatedAt = DateTime.UtcNow;
    }

    public void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;

    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;
}
