using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

/// <summary>
/// What a supplier calls one of the company's products, learned when its invoices are recorded. A product bought from
/// several suppliers has one row per supplier and code.
/// </summary>
public class SupplierProduct : ICompanyEntity
{
    public const int MaxKeyLength = 300;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string SupplierTaxNumber { get; private set; } = null!;
    /// <summary>The supplier's item code, or the line's description when its invoice carries none.</summary>
    public string SupplierKey { get; private set; } = null!;
    /// <summary>Null when the line is a service or an expense that has no product.</summary>
    public Guid? ProductId { get; private set; }

    private SupplierProduct() { }

    public SupplierProduct(string supplierTaxNumber, string supplierKey, Guid? productId)
    {
        Guard.Against(string.IsNullOrWhiteSpace(supplierTaxNumber), "Tedarikçi vergi numarası gerekli.");
        Guard.Against(string.IsNullOrWhiteSpace(supplierKey), "Tedarikçi ürün kodu gerekli.");
        Id = Guid.NewGuid();
        SupplierTaxNumber = supplierTaxNumber;
        SupplierKey = supplierKey;
        ProductId = productId;
    }

    public void Link(Guid? productId) => ProductId = productId;

    public static string KeyOf(string? productCode, string description)
    {
        var key = (string.IsNullOrWhiteSpace(productCode) ? description : productCode).Trim().ToUpperInvariant();
        return key.Length > MaxKeyLength ? key[..MaxKeyLength] : key;
    }
}
