using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using FluentValidation.Results;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;
using Inventory.Application.Abstractions;
using Inventory.Barcodes;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Barcodes;

/// <summary>Maps the kind stored on a product barcode to the generator's kind; null for a hand-entered value (no rules).</summary>
public static class BarcodeKinds
{
    public static BarcodeType? ToType(BarcodeSymbology symbology) =>
        symbology == BarcodeSymbology.Other ? null : Enum.Parse<BarcodeType>(symbology.ToString());

    public static BarcodeSymbology ToSymbology(BarcodeType type) => Enum.Parse<BarcodeSymbology>(type.ToString());

    /// <summary>The Turkish reason a value does not fit its kind, or null when it does (or the kind is free).</summary>
    public static string? Problem(BarcodeSymbology symbology, string? value)
    {
        if (ToType(symbology) is not { } type)
            return null;

        var result = BarcodeRules.Validate(type, value);
        if (result.IsValid)
            return null;

        return result.Error switch
        {
            BarcodeValidationError.Empty => "Barkod boş olamaz.",
            BarcodeValidationError.TooLong => $"'{value}' bu barkod türü için çok uzun.",
            BarcodeValidationError.InvalidLength => $"'{value}' bu barkod türü için yanlış uzunlukta.",
            BarcodeValidationError.InvalidCharacters => $"'{value}' bu barkod türünde bulunmayan karakterler içeriyor.",
            BarcodeValidationError.InvalidCheckDigit => $"'{value}' barkodunun kontrol hanesi yanlış.",
            _ => $"'{value}' barkodu geçersiz.",
        };
    }
}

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

public record GeneratedBarcodeDto(string Value, BarcodeSymbology Symbology);

/// <summary>The next barcode of a kind that no product of the company has yet.</summary>
/// <param name="Prefix">Numeric company prefix for the numeric kinds (default: the internal-use range), free text for the others.</param>
/// <param name="CartonIndicator">ITF-14 only: the packaging indicator digit.</param>
/// <param name="FromEan13">ITF-14 only: derive the carton number from this EAN-13 instead of counting.</param>
public record GenerateBarcodeQuery(BarcodeType Type, string? Prefix = null, int CartonIndicator = 1, string? FromEan13 = null)
    : IRequest<GeneratedBarcodeDto>,
        IInventoryRequest;

public class GenerateBarcodeValidator : AbstractValidator<GenerateBarcodeQuery>
{
    public GenerateBarcodeValidator()
    {
        RuleFor(q => q.Type).IsInEnum();
        RuleFor(q => q.CartonIndicator).InclusiveBetween(0, 9);
        RuleFor(q => q.Prefix).MaximumLength(20).When(q => q.Prefix != null);
    }
}

public class GenerateBarcodeHandler(IInventoryDbContext db) : IRequestHandler<GenerateBarcodeQuery, GeneratedBarcodeDto>
{
    private const int MaxTries = 1000;

    public async Task<GeneratedBarcodeDto> Handle(GenerateBarcodeQuery request, CancellationToken cancellationToken)
    {
        var symbology = BarcodeKinds.ToSymbology(request.Type);

        try
        {
            if (request.Type == BarcodeType.Itf14 && !string.IsNullOrWhiteSpace(request.FromEan13))
            {
                var carton = BarcodeGenerator.CartonFromEan13(request.FromEan13.Trim(), request.CartonIndicator);
                return new GeneratedBarcodeDto(carton, symbology);
            }

            // Start after the barcodes the company already has, and step over any value that is taken.
            var counter = await db.ProductBarcodes.LongCountAsync(cancellationToken) + 1;
            for (var i = 0; i < MaxTries; i++, counter++)
            {
                var value = BarcodeGenerator.Next(request.Type, request.Prefix, counter, request.CartonIndicator);
                if (!await db.ProductBarcodes.AnyAsync(b => b.Value == value, cancellationToken))
                    return new GeneratedBarcodeDto(value, symbology);
            }
        }
        catch (ArgumentException e)
        {
            throw new ValidationException([new ValidationFailure(nameof(GenerateBarcodeQuery.Prefix), e.Message)]);
        }

        throw new ValidationException([new ValidationFailure(nameof(GenerateBarcodeQuery.Prefix), "Bu önekle boş barkod bulunamadı; başka bir önek deneyin.")]);
    }
}
