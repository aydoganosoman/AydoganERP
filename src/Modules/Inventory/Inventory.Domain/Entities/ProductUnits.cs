using BuildingBlocks.Domain.Common;
using Inventory.Domain.Enums;

namespace Inventory.Domain.Entities;

public partial class Product
{
    public const int MaxBarcodeLength = 100;

    /// <summary>Units besides the base unit; load them (and the barcodes) before changing either.</summary>
    public List<ProductUnit> Units { get; private set; } = [];

    /// <summary>Barcodes of the base unit and of the additional units.</summary>
    public List<ProductBarcode> Barcodes { get; private set; } = [];

    /// <summary>The base unit's primary barcode, if it has one.</summary>
    public string? Barcode => Barcodes.Where(b => b.ProductUnitId is null).OrderByDescending(b => b.IsPrimary).Select(b => b.Value).FirstOrDefault();

    /// <summary>Sets the additional units: known ids are updated, new ones added, the rest removed together with their barcodes.</summary>
    public void ReplaceUnits(IReadOnlyList<ProductUnitInput> inputs)
    {
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { UnitCode };
        var ids = new HashSet<Guid>();
        var cleaned = new List<ProductUnitInput>();
        foreach (var input in inputs)
        {
            var code = Clean(input.UnitCode)?.ToUpperInvariant();
            Guard.Against(code is null || !CodePattern().IsMatch(code), "Birim kodu geçersiz.");
            Guard.Against(!codes.Add(code!), $"'{code}' birimi bu üründe birden fazla kez geçiyor.");
            Guard.Against(input.Id == Guid.Empty || !ids.Add(input.Id), "Birim kimliği geçersiz.");
            Guard.Against(input.Multiplier <= 0, "Birim çarpanı sıfırdan büyük olmalı.");
            Guard.Against(input.SalesPrice < 0 || input.PurchasePrice < 0, "Birim fiyatı negatif olamaz.");
            cleaned.Add(input with { UnitCode = code! });
        }

        var removed = Units.Where(u => !ids.Contains(u.Id)).Select(u => u.Id).ToHashSet();
        Units.RemoveAll(u => removed.Contains(u.Id));
        Barcodes.RemoveAll(b => b.ProductUnitId is { } unitId && removed.Contains(unitId));

        foreach (var input in cleaned)
        {
            var existing = Units.FirstOrDefault(u => u.Id == input.Id);
            if (existing is null)
                Units.Add(new ProductUnit(input.Id, Id, input));
            else
                existing.Apply(input);
        }
    }

    /// <summary>
    /// Sets all barcodes: a value already held is updated in place, new values are added, the rest removed. Each unit with
    /// barcodes ends up with exactly one primary: the one marked, else the first.
    /// </summary>
    public void ReplaceBarcodes(IReadOnlyList<ProductBarcodeInput> inputs)
    {
        var values = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleaned = new List<ProductBarcodeInput>();
        foreach (var input in inputs)
        {
            var value = Clean(input.Value);
            Guard.Against(value is null, "Barkod boş olamaz.");
            Guard.Against(value!.Length > MaxBarcodeLength, $"Barkod en fazla {MaxBarcodeLength} karakter olabilir.");
            Guard.Against(value.Any(char.IsWhiteSpace), $"'{value}' barkodu boşluk içeremez.");
            Guard.Against(!values.Add(value), $"'{value}' barkodu bu üründe birden fazla kez geçiyor.");
            Guard.Against(!Enum.IsDefined(input.Symbology), "Barkod türü geçersiz.");
            Guard.Against(
                input.UnitId is { } unitId && Units.All(u => u.Id != unitId),
                $"'{value}' barkodunun birimi bu üründe yok."
            );
            cleaned.Add(input with { Value = value });
        }

        foreach (var unit in cleaned.GroupBy(b => b.UnitId))
        {
            Guard.Against(unit.Count(b => b.IsPrimary) > 1, "Bir birimin yalnızca bir ana barkodu olabilir.");
        }

        // The first barcode of a unit without a marked one becomes its primary.
        var withPrimary = cleaned
            .GroupBy(b => b.UnitId)
            .SelectMany(g => g.Any(b => b.IsPrimary) ? g : g.Select((b, i) => i == 0 ? b with { IsPrimary = true } : b))
            .ToList();

        Barcodes.RemoveAll(b => !values.Contains(b.Value));
        foreach (var input in withPrimary)
        {
            var existing = Barcodes.FirstOrDefault(b => string.Equals(b.Value, input.Value, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
                Barcodes.Add(new ProductBarcode(Guid.NewGuid(), Id, input));
            else
                existing.Apply(input);
        }
    }

    /// <summary>
    /// An additional unit by its code; null for the base unit (or no code). An unknown code is an error, so a typo
    /// cannot be taken for the base unit and move the wrong amount of stock.
    /// </summary>
    public ProductUnit? FindUnit(string? unitCode)
    {
        var code = unitCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || code == UnitCode)
            return null;

        var unit = Units.FirstOrDefault(u => u.UnitCode == code);
        Guard.Against(unit is null, $"'{code}' bu ürünün birimi değil.");
        return unit;
    }

    /// <summary>
    /// What a save of the card does with units and barcodes: a list that is sent replaces what the product has; without a list
    /// the units stay, and the plain barcode (the older single-barcode field) sets the base unit's barcode.
    /// </summary>
    public void ApplyUnitsAndBarcodes(
        IReadOnlyList<ProductUnitInput>? units,
        IReadOnlyList<ProductBarcodeInput>? barcodes,
        string? plainBarcode
    )
    {
        if (units is not null)
            ReplaceUnits(units);

        if (barcodes is not null)
            ReplaceBarcodes(barcodes);
        else if (units is null || plainBarcode is not null)
            SetBaseBarcode(plainBarcode);
    }

    /// <summary>Makes the value the base unit's only barcode, or clears the base unit's barcodes when it is null.</summary>
    public void SetBaseBarcode(string? value)
    {
        var rest = Barcodes
            .Where(b => b.ProductUnitId is not null)
            .Select(b => new ProductBarcodeInput(b.ProductUnitId, b.Value, b.Symbology, b.IsPrimary));
        var current = Barcodes.FirstOrDefault(b => b.ProductUnitId is null && b.IsPrimary);
        var cleaned = Clean(value);
        var baseBarcodes = cleaned is null
            ? []
            : new[] { new ProductBarcodeInput(null, cleaned, current?.Value == cleaned ? current.Symbology : BarcodeSymbology.Other, true) };
        ReplaceBarcodes(baseBarcodes.Concat(rest).ToList());
    }
}
