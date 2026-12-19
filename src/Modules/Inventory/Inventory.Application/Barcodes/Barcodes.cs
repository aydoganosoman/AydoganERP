using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using FluentValidation.Results;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;
using Inventory.Application.Abstractions;
using Inventory.Barcodes;
using Inventory.Domain.Entities;
using CompanySettings.Contracts;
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

/// <summary>The next barcode of a kind that no product of the company has yet; the number is taken from the company's counter.</summary>
/// <param name="Prefix">Numeric prefix for the numeric kinds (default: the company's EAN-13 prefix, else the internal-use range), free text for the others.</param>
/// <param name="CartonIndicator">ITF-14 only: the packaging indicator digit.</param>
/// <param name="FromEan13">ITF-14 only: derive the carton number from this EAN-13 instead of counting.</param>
public record GenerateBarcodeCommand(BarcodeType Type, string? Prefix = null, int CartonIndicator = 1, string? FromEan13 = null)
    : IRequest<GeneratedBarcodeDto>,
        IInventoryRequest;

public class GenerateBarcodeValidator : AbstractValidator<GenerateBarcodeCommand>
{
    public GenerateBarcodeValidator()
    {
        RuleFor(q => q.Type).IsInEnum();
        RuleFor(q => q.CartonIndicator).InclusiveBetween(0, 9);
        RuleFor(q => q.Prefix).MaximumLength(20).When(q => q.Prefix != null);
    }
}

public class GenerateBarcodeHandler(IInventoryDbContext db, IBarcodeSequences sequences, IBarcodeSettings settings)
    : IRequestHandler<GenerateBarcodeCommand, GeneratedBarcodeDto>
{
    private const int MaxTries = 1000;

    public async Task<GeneratedBarcodeDto> Handle(GenerateBarcodeCommand request, CancellationToken cancellationToken)
    {
        var symbology = BarcodeKinds.ToSymbology(request.Type);

        if (request.Type == BarcodeType.Itf14 && !string.IsNullOrWhiteSpace(request.FromEan13))
        {
            var carton = Generated(() => BarcodeGenerator.CartonFromEan13(request.FromEan13.Trim(), request.CartonIndicator));
            return new GeneratedBarcodeDto(carton, symbology);
        }

        var transaction = db.CurrentDbTransaction
            ?? throw new InvalidOperationException("Generating a barcode must run inside the request transaction.");

        var given = request.Prefix;
        // A carton number is built on the EAN-13 number space, so it takes the same prefix and the same counter.
        var usesGs1Prefix = request.Type is BarcodeType.Ean13 or BarcodeType.Itf14;
        if (usesGs1Prefix && string.IsNullOrWhiteSpace(given))
        {
            given = await settings.Ean13PrefixAsync(transaction, cancellationToken);
        }

        var prefix = BarcodeGenerator.EffectivePrefix(request.Type, given);
        var counterKind = request.Type == BarcodeType.Itf14 ? BarcodeSymbology.Ean13 : symbology;
        var startAt = await FirstNumberAsync(counterKind, prefix, cancellationToken);
        for (var i = 0; i < MaxTries; i++)
        {
            var counter = await sequences.NextAsync(transaction, counterKind, prefix, startAt, cancellationToken);
            var value = Generated(() => BarcodeGenerator.Next(request.Type, prefix, counter, request.CartonIndicator));
            // A value typed by hand may already hold the number.
            if (!await db.ProductBarcodes.AnyAsync(b => b.Value == value, cancellationToken))
                return new GeneratedBarcodeDto(value, symbology);
        }

        throw Refused("Bu önekle boş barkod bulunamadı; başka bir önek deneyin.");
    }

    private static ValidationException Refused(string message) =>
        new([new ValidationFailure(nameof(GenerateBarcodeCommand.Prefix), message)]);

    // The generator's refusals in words for the person: the number no longer fits behind the prefix, or the input is wrong.
    private static string Generated(Func<string> generate)
    {
        try
        {
            return generate();
        }
        catch (InvalidOperationException)
        {
            throw Refused("Bu önekle üretilebilecek barkod numaraları tükendi; firma ayarlarındaki EAN-13 önekini kontrol edin.");
        }
        catch (ArgumentException e)
        {
            throw Refused(e.Message);
        }
    }

    // A counter that does not exist yet starts after the highest number the company's barcodes already use.
    private async Task<long> FirstNumberAsync(BarcodeSymbology counterKind, string prefix, CancellationToken cancellationToken)
    {
        if (await db.BarcodeSequences.AnyAsync(s => s.Symbology == counterKind && s.Prefix == prefix, cancellationToken))
            return 1; // Not used: the counter exists.

        var values = await db.ProductBarcodes.AsNoTracking().Select(b => b.Value).ToListAsync(cancellationToken);
        var type = BarcodeKinds.ToType(counterKind)!.Value;
        var used = values
            .Select(v => BarcodeGenerator.CounterOf(type, prefix, v)
                ?? (type == BarcodeType.Ean13 ? BarcodeGenerator.CounterOf(BarcodeType.Itf14, prefix, v) : null))
            .Max();
        return (used ?? 0) + 1;
    }
}
