using System.Globalization;
using System.Text.RegularExpressions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using Inventory.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Application.Features.Products.Queries.GetNextProductCode;

public sealed class GetNextProductCodeQueryHandler(
    IInventoryDbContext db,
    ICodeCounterService? codeCounters = null) : IQueryHandler<GetNextProductCodeQuery, string>
{
    public async Task<string> Handle(GetNextProductCodeQuery request, CancellationToken cancellationToken)
    {
        var hasOverride = !string.IsNullOrWhiteSpace(request.Prefix);
        string effectivePrefix;
        int digitLength = 5;
        long configuredLast = 0;

        if (codeCounters is not null)
        {
            var config = await codeCounters.GetConfigAsync(CodeCounterType.Product, db.CurrentDbTransaction, cancellationToken);
            digitLength = config.DigitLength;
            configuredLast = config.LastNumber;
            effectivePrefix = hasOverride
                ? NormalizeOverridePrefix(request.Prefix!)
                : config.Prefix;
            if (hasOverride && !string.Equals(effectivePrefix, config.Prefix, StringComparison.OrdinalIgnoreCase))
            {
                configuredLast = 0;
            }
        }
        else
        {
            effectivePrefix = hasOverride ? NormalizeOverridePrefix(request.Prefix!) : "STK-";
        }

        var pattern = $"^{Regex.Escape(effectivePrefix)}[0-9]+$";
        var lastCode = await db.Products
            .AsNoTracking()
            .Where(p => Regex.IsMatch(p.Sku, pattern))
            .OrderByDescending(p => p.Sku.Length)
            .ThenByDescending(p => p.Sku)
            .Select(p => p.Sku)
            .FirstOrDefaultAsync(cancellationToken);

        var existingMax = lastCode is null
            ? 0L
            : long.Parse(lastCode[effectivePrefix.Length..], CultureInfo.InvariantCulture);

        var next = Math.Max(configuredLast, existingMax) + 1;
        return $"{effectivePrefix}{next.ToString(CultureInfo.InvariantCulture).PadLeft(digitLength, '0')}";
    }

    private static string NormalizeOverridePrefix(string raw)
    {
        var normalized = raw.Trim().ToUpperInvariant();
        return normalized.EndsWith('-') || normalized.EndsWith('_') || normalized.EndsWith('/')
            ? normalized
            : $"{normalized}-";
    }
}
