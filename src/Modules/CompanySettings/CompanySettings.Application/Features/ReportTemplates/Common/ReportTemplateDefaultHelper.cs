using CompanySettings.Application.Abstractions;
using CompanySettings.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CompanySettings.Application.Features.ReportTemplates.Common;

internal static class ReportTemplateDefaultHelper
{
    public static async Task ClearScopeDefaultsAsync(
        ICompanySettingsDbContext db,
        ReportDocumentType documentType,
        Guid? branchId,
        Guid? excludeId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var query = db.ReportTemplates.Where(t =>
            t.DocumentType == documentType
            && t.BranchId == branchId
            && t.IsDefault
            && t.IsActive);

        if (excludeId.HasValue)
        {
            query = query.Where(t => t.Id != excludeId.Value);
        }

        var currentDefaults = await query.ToListAsync(cancellationToken);
        if (currentDefaults.Count == 0)
        {
            return;
        }

        foreach (var current in currentDefaults)
        {
            current.SetDefault(false, nowUtc);
        }

        // Flush unsets before promoting/inserting a new default to satisfy PostgreSQL partial unique indexes.
        await db.SaveChangesAsync(cancellationToken);
    }

    public static async Task<bool> PromoteFallbackDefaultAsync(
        ICompanySettingsDbContext db,
        ReportDocumentType documentType,
        Guid? branchId,
        Guid? excludeId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var query = db.ReportTemplates.Where(t =>
            t.DocumentType == documentType
            && t.BranchId == branchId
            && t.IsActive);

        if (excludeId.HasValue)
        {
            query = query.Where(t => t.Id != excludeId.Value);
        }

        var fallback = await query
            .OrderByDescending(t => t.IsSystem)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (fallback is null)
        {
            return false;
        }

        fallback.SetDefault(true, nowUtc);
        return true;
    }
}
