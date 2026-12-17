namespace Inventory.Contracts;

/// <summary>A product card's sales price and VAT, as other modules price a document line from it.</summary>
/// <param name="Currency">ISO 4217 code of <paramref name="SalesPrice"/>, e.g. "TRY".</param>
public record ProductSalesInfo(
    Guid ProductId,
    decimal SalesPrice,
    bool PriceIncludesVat,
    decimal SalesVatRate,
    string? VatExemptionCode,
    string Currency
);

/// <summary>Reads the current company's product cards. Implemented by the inventory module.</summary>
public interface IProductSalesTerms
{
    /// <summary>The cards of the given products that exist; unknown ids are left out.</summary>
    Task<IReadOnlyList<ProductSalesInfo>> GetAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default
    );
}
