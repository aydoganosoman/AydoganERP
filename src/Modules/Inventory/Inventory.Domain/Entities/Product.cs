using System;
using BuildingBlocks.Domain.Interfaces;

namespace Inventory.Domain.Entities;

public class Product : ITenantEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; } // Implements ITenantEntity
    public string Name { get; private set; } = null!;
    public string Sku { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }

    // EF Core constructor
    private Product() { }

    public Product(Guid id, string name, string sku, decimal price, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name cannot be empty.", nameof(name));
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("Sku cannot be empty.", nameof(sku));
        if (price < 0) throw new ArgumentException("Price cannot be negative.", nameof(price));

        Id = id;
        Name = name;
        Sku = sku.ToUpperInvariant();
        Price = price;
        StockQuantity = stockQuantity;
    }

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
