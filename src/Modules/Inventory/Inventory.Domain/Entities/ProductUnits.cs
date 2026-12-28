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

    /// <summary>Named sales/purchase prices attached to the base unit or additional units.</summary>
    public List<ProductPrice> Prices { get; private set; } = [];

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
        Prices.RemoveAll(p => p.ProductUnitId is { } unitId && removed.Contains(unitId));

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

    /// <summary>
    /// Replaces named prices across the base unit and additional units. Existing ids are updated, new rows inserted,
    /// and omitted rows removed. At most one default price is allowed per (UnitCode, Direction, Currency).
    /// </summary>
    public void ReplacePrices(
        IReadOnlyList<ProductPriceInput> inputs,
        IReadOnlyDictionary<Guid, PriceList> priceLists)
    {
        var resolved = new List<ResolvedPrice>(inputs.Count);
        var ids = new HashSet<Guid>();

        foreach (var input in inputs)
        {
            ProductUnit? unit;
            string unitCode;
            if (input.UnitId is { } uid)
            {
                unit = Units.FirstOrDefault(u => u.Id == uid)
                    ?? throw new BuildingBlocks.Domain.Common.DomainException("Fiyat satırındaki birim bu üründe bulunamadı.");
                unitCode = unit.UnitCode;
            }
            else
            {
                unit = FindUnit(input.UnitCode);
                unitCode = unit?.UnitCode ?? UnitCode;
            }

            PriceList? priceList = null;
            if (input.PriceListId is { } plId)
            {
                Guard.Against(!priceLists.TryGetValue(plId, out priceList), "Seçilen fiyat listesi bulunamadı.");
            }

            var direction = input.Direction ?? priceList?.Direction ?? PriceDirection.Sales;
            Guard.Against(!Enum.IsDefined(direction), "Fiyat yönü geçersiz.");
            Guard.Against(
                priceList is not null && input.Direction.HasValue && input.Direction.Value != priceList.Direction,
                $"'{priceList?.Name}' fiyat listesinin yönü ile fiyat satırı yönü uyuşmuyor.");

            var priceName = Clean(input.PriceName) ?? priceList?.Name;
            Guard.Against(string.IsNullOrWhiteSpace(priceName), "Fiyat adı boş olamaz.");
            Guard.Against(priceName!.Length > ProductPrice.MaxPriceNameLength,
                $"Fiyat adı en fazla {ProductPrice.MaxPriceNameLength} karakter olabilir.");

            Guard.Against(input.Amount < 0, "Fiyat tutarı negatif olamaz.");
            var currency = BuildingBlocks.Domain.Common.CurrencyCodes.Normalize(input.Currency ?? priceList?.Currency ?? Currency);
            var includesVat = input.PriceIncludesVat ?? priceList?.PriceIncludesVat ?? PriceIncludesVat;
            Guard.Against(input.MinQuantity is <= 0, "Minimum miktar sıfırdan büyük olmalı.");
            Guard.Against(input.ValidFrom.HasValue && input.ValidTo.HasValue && input.ValidTo.Value < input.ValidFrom.Value,
                "Geçerlilik bitiş tarihi başlangıç tarihinden önce olamaz.");

            Guid? targetId = null;
            if (input.Id is { } existingId && existingId != Guid.Empty)
            {
                Guard.Against(!ids.Add(existingId), "Fiyat satırı kimliği tekrarlanıyor.");
                targetId = existingId;
            }

            resolved.Add(new ResolvedPrice(
                targetId,
                unit?.Id,
                unitCode,
                priceList?.Id,
                priceName,
                direction,
                input.Amount,
                currency,
                includesVat,
                input.IsDefault,
                input.MinQuantity,
                input.ValidFrom,
                input.ValidTo));
        }

        foreach (var group in resolved.Where(r => r.IsDefault).GroupBy(r => (r.UnitCode, r.Direction, r.Currency)))
        {
            Guard.Against(group.Count() > 1,
                $"'{group.Key.UnitCode}' birimi ve '{group.Key.Currency}' para birimi için yalnızca bir varsayılan fiyat belirlenebilir.");
        }

        var keptIds = resolved.Where(r => r.Id.HasValue).Select(r => r.Id!.Value).ToHashSet();
        Prices.RemoveAll(p => !keptIds.Contains(p.Id));

        foreach (var r in resolved)
        {
            var existing = r.Id.HasValue ? Prices.FirstOrDefault(p => p.Id == r.Id.Value) : null;
            if (existing is null)
            {
                Prices.Add(new ProductPrice(
                    r.Id ?? Guid.NewGuid(),
                    Id,
                    r.UnitId,
                    r.UnitCode,
                    r.PriceListId,
                    r.PriceName,
                    r.Direction,
                    r.Amount,
                    r.Currency,
                    r.PriceIncludesVat,
                    r.IsDefault,
                    r.MinQuantity,
                    r.ValidFrom,
                    r.ValidTo));
            }
            else
            {
                existing.Apply(
                    r.UnitId,
                    r.UnitCode,
                    r.PriceListId,
                    r.PriceName,
                    r.Direction,
                    r.Amount,
                    r.Currency,
                    r.PriceIncludesVat,
                    r.IsDefault,
                    r.MinQuantity,
                    r.ValidFrom,
                    r.ValidTo);
            }
        }
    }

    private sealed record ResolvedPrice(
        Guid? Id,
        Guid? UnitId,
        string UnitCode,
        Guid? PriceListId,
        string PriceName,
        PriceDirection Direction,
        decimal Amount,
        string Currency,
        bool PriceIncludesVat,
        bool IsDefault,
        decimal? MinQuantity,
        DateOnly? ValidFrom,
        DateOnly? ValidTo);
}
