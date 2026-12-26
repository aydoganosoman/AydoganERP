using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.DocumentSeries.Dtos;
using Microsoft.EntityFrameworkCore;
using DocumentSeriesEntity = CompanySettings.Domain.Entities.DocumentSeries;

namespace CompanySettings.Application.Features.DocumentSeries.Common;

internal static class DefaultSeries
{
    /// <summary>A series is used once it has given a number; a starting number alone does not count.</summary>
    public static Task<bool> IsUsedAsync(this ICompanySettingsDbContext db, Guid seriesId, CancellationToken cancellationToken) =>
        db.DocumentSeriesCounters.AnyAsync(c => c.SeriesId == seriesId && c.LastNumber >= c.StartNumber, cancellationToken);

    public static async Task<IReadOnlyList<SeriesYearDto>> YearsAsync(this ICompanySettingsDbContext db, Guid seriesId,
        CancellationToken cancellationToken) =>
        await db.DocumentSeriesCounters.AsNoTracking().Where(c => c.SeriesId == seriesId).OrderBy(c => c.Year)
            .Select(c => new SeriesYearDto(c.Year, c.LastNumber + 1)).ToListAsync(cancellationToken);

    /// <summary>A document type has one default series per scope (company-wide null or branch); choosing a new one clears the old in the same scope.</summary>
    public static async Task ClearOthersAsync(this ICompanySettingsDbContext db, DocumentSeriesEntity series, CancellationToken cancellationToken)
    {
        var others = await db.DocumentSeries
            .Where(s => s.DocumentType == series.DocumentType && s.BranchId == series.BranchId && s.IsDefault && s.Id != series.Id)
            .ToListAsync(cancellationToken);
        others.ForEach(s => s.UnsetDefault());
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>True when no other active series of this type and branch scope is the default, so the given one should become it.</summary>
    public static async Task<bool> LacksDefaultAsync(this ICompanySettingsDbContext db, DocumentSeriesEntity series, CancellationToken cancellationToken) =>
        !await db.DocumentSeries.AnyAsync(
            s => s.DocumentType == series.DocumentType && s.BranchId == series.BranchId && s.IsDefault && s.IsActive && s.Id != series.Id,
            cancellationToken);
}
