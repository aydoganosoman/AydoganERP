using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public enum ProductType { Goods = 0, Service = 1 }

public class Product : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string Name { get; private set; } = null!;
    public string Sku { get; private set; } = null!;
    public string? Description { get; private set; }
    public string? Barcode { get; private set; }
    public string? Unit { get; private set; }
    public ProductType ProductType { get; private set; }
    public Guid? CategoryId { get; private set; }
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public bool IsActive { get; private set; }

    private Product() { }

    public Product(Guid id, string name, string sku, decimal price, int stockQuantity,
        string? description = null, string? barcode = null, string? unit = null,
        ProductType productType = ProductType.Goods, Guid? categoryId = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("Sku cannot be empty.", nameof(sku));
        if (price < 0) throw new ArgumentException("Price cannot be negative.", nameof(price));

        Id = id;
        Name = name.Trim();
        Sku = sku.ToUpperInvariant();
        Price = price;
        StockQuantity = stockQuantity;
        Description = description?.Trim();
        Barcode = barcode?.Trim();
        Unit = unit?.Trim();
        ProductType = productType;
        CategoryId = categoryId;
        IsActive = true;
    }

    public void Update(string name, decimal price, string? description, string? barcode,
        string? unit, ProductType productType, Guid? categoryId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name cannot be empty.", nameof(name));
        if (price < 0) throw new ArgumentException("Price cannot be negative.", nameof(price));
        Name = name.Trim();
        Price = price;
        Description = description?.Trim();
        Barcode = barcode?.Trim();
        Unit = unit?.Trim();
        ProductType = productType;
        CategoryId = categoryId;
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice < 0) throw new ArgumentException("Price cannot be negative.", nameof(newPrice));
        Price = newPrice;
    }

    public void AdjustStock(int quantity)
    {
        if (StockQuantity + quantity < 0) throw new InvalidOperationException("Insufficient stock.");
        StockQuantity += quantity;
    }
}
