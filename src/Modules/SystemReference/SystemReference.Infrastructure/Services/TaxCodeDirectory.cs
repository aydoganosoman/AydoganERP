using Microsoft.EntityFrameworkCore;
using SystemReference.Contracts;
using SystemReference.Infrastructure.Data;

namespace SystemReference.Infrastructure.Services;

public class TaxCodeDirectory(SystemReferenceDbContext db) : ITaxCodeDirectory
{
    public async Task<string?> FindProblemAsync(
        IEnumerable<string?> vatExemptionCodes,
        IEnumerable<string?> withholdingCodes,
        CancellationToken cancellationToken = default
    )
    {
        var exemptions = Entered(vatExemptionCodes);
        if (exemptions.Count > 0)
        {
            var known = await db.VatExemptionCodes.AsNoTracking().Where(c => exemptions.Contains(c.Code)).Select(c => c.Code)
                .ToListAsync(cancellationToken);
            if (exemptions.Except(known).FirstOrDefault() is { } code)
                return $"'{code}' GİB'in istisna kodu listesinde yok.";
        }

        var withholdings = Entered(withholdingCodes);
        if (withholdings.Count > 0)
        {
            var known = await db.WithholdingCodes.AsNoTracking().Where(c => withholdings.Contains(c.Code)).Select(c => c.Code)
                .ToListAsync(cancellationToken);
            if (withholdings.Except(known).FirstOrDefault() is { } code)
                return $"'{code}' GİB'in tevkifat kodu listesinde yok.";
        }

        return null;
    }

    private static List<string> Entered(IEnumerable<string?> codes) =>
        codes.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c!.Trim()).Distinct().ToList();
}
