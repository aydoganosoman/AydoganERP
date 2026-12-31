using BuildingBlocks.Application.Common.Exceptions;
using FluentValidation.Results;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using SystemReference.Contracts;

namespace Inventory.Application.Common.Helpers;

/// <summary>Resolves and enforces mandatory origin country selection or GS1 barcode inference for non-service products.</summary>
public static class OriginCountryResolver
{
    public const string InvalidCountryMessage = "Seçilen menşei ülke kodu geçersiz.";
    public const string RequiredOriginMessage =
        "Ticari stok kartları için menşei ülke zorunludur; geçerli bir GS1 barkod girin veya menşei ülke seçin.";

    public static async Task<(string? Code, string? Name)> ResolveAsync(
        ICountryDirectory countryDirectory,
        ProductType productType,
        string? explicitCode,
        IEnumerable<ProductBarcode> barcodes,
        CancellationToken cancellationToken = default
    )
    {
        if (productType == ProductType.Service)
        {
            return (null, null);
        }

        if (!string.IsNullOrWhiteSpace(explicitCode))
        {
            var normalized = explicitCode.Trim().ToUpperInvariant();
            var country = await countryDirectory.GetByCodeAsync(normalized, cancellationToken);
            if (country is null)
            {
                throw new ValidationException([new ValidationFailure("OriginCountryCode", InvalidCountryMessage)]);
            }

            return (country.Code, country.NameTr);
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var barcode in barcodes.OrderByDescending(b => b.IsPrimary))
        {
            if (string.IsNullOrWhiteSpace(barcode.Value))
            {
                continue;
            }

            var value = barcode.Value.Trim();
            if (!seen.Add(value))
            {
                continue;
            }

            var result = await countryDirectory.ResolveByBarcodeAsync(value, cancellationToken);
            if (result.Matched)
            {
                return (result.CountryCode, result.CountryNameTr);
            }
        }

        throw new ValidationException([new ValidationFailure("OriginCountryCode", RequiredOriginMessage)]);
    }
}
