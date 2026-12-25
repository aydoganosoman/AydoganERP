using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using FluentValidation.Results;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Barcodes.Common;
using Inventory.Application.Features.Barcodes.Dtos;
using Inventory.Barcodes;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Inventory.Barcodes.Enums;
using Inventory.Domain.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Inventory.Application.Features.Barcodes.Commands.GenerateBarcode;

public class GenerateBarcodeCommandHandler(IInventoryDbContext db, IBarcodeSequences sequences, IBarcodeSettings settings)
    : ICommandHandler<GenerateBarcodeCommand, GeneratedBarcodeDto>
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
