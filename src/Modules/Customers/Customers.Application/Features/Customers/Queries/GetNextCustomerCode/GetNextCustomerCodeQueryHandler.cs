using System.Globalization;
using System.Text.RegularExpressions;
using BuildingBlocks.Application.Messaging;
using CompanySettings.Contracts;
using CompanySettings.Contracts.Enums;
using Customers.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Customers.Application.Features.Customers.Queries.GetNextCustomerCode;

public class GetNextCustomerCodeQueryHandler : IQueryHandler<GetNextCustomerCodeQuery, string>
{
    private readonly ICustomerDbContext _db;
    private readonly ICodeCounterService? _codeCounters;

    public GetNextCustomerCodeQueryHandler(ICustomerDbContext db, ICodeCounterService? codeCounters = null)
    {
        _db = db;
        _codeCounters = codeCounters;
    }

    public async Task<string> Handle(GetNextCustomerCodeQuery request, CancellationToken cancellationToken)
    {
        var hasOverride = !string.IsNullOrWhiteSpace(request.Prefix);
        string effectivePrefix;
        int digitLength = 5;
        long configuredLast = 0;

        if (_codeCounters is not null)
        {
            var config = await _codeCounters.GetConfigAsync(CodeCounterType.Customer, _db.CurrentDbTransaction, cancellationToken);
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
            effectivePrefix = hasOverride ? NormalizeOverridePrefix(request.Prefix!) : "CRI-";
        }

        var pattern = $"^{Regex.Escape(effectivePrefix)}[0-9]+$";
        var lastCode = await _db.Customers
            .AsNoTracking()
            .Where(c => Regex.IsMatch(c.Code, pattern))
            .OrderByDescending(c => c.Code.Length)
            .ThenByDescending(c => c.Code)
            .Select(c => c.Code)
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
