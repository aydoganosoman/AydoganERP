using FluentValidation;
using Inventory.Domain.Entities;

namespace Inventory.Application.Features.Barcodes.Common;

/// <summary>Adds the per-kind rules to a validator of a command that carries barcodes.</summary>
public static class BarcodeValidation
{
    public static IRuleBuilderOptionsConditions<T, IReadOnlyList<ProductBarcodeInput>?> MustFitTheirKind<T>(
        this IRuleBuilder<T, IReadOnlyList<ProductBarcodeInput>?> rule
    ) =>
        rule.Custom(
            (list, context) =>
            {
                foreach (var barcode in list ?? [])
                {
                    if (BarcodeKinds.Problem(barcode.Symbology, barcode.Value?.Trim()) is { } problem)
                        context.AddFailure("Barcodes", problem);
                }
            }
        );
}
