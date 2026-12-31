using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Contracts;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CompanySettings.Infrastructure.Services;

public sealed class ReportTemplateSeeder(IServiceScopeFactory scopeFactory) : IReportTemplateSeeder
{
    public async Task<int> SeedForCompanyAsync(Guid tenantId, Guid companyId, CancellationToken ct = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        tenantContext.SetTenant(tenantId);
        tenantContext.SetCompany(companyId);

        var db = scope.ServiceProvider.GetRequiredService<ICompanySettingsDbContext>();
        await using var tx = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var (inserted, _) = await SeedMissingAsync(db, DateTime.UtcNow, ct);
        if (inserted > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        if (tx is not null)
        {
            await tx.CommitAsync(ct);
        }

        return inserted;
    }

    internal static async Task<(int Inserted, int Skipped)> SeedMissingAsync(
        ICompanySettingsDbContext db,
        DateTime nowUtc,
        CancellationToken ct)
    {
        var systemTemplates = await db.SystemReportTemplates
            .AsNoTracking()
            .Where(t => t.IsActive && t.SeedOnTenantCreate)
            .OrderBy(t => t.DocumentType)
            .ThenBy(t => t.SortOrder)
            .ThenBy(t => t.Name)
            .ToListAsync(ct);

        if (systemTemplates.Count == 0)
        {
            return (0, 0);
        }

        var existingSourceIds = await db.ReportTemplates
            .AsNoTracking()
            .Where(t => t.IsSystem && t.SourceSystemTemplateId != null)
            .Select(t => t.SourceSystemTemplateId!.Value)
            .ToListAsync(ct);
        var existingSourceSet = existingSourceIds.ToHashSet();

        var existingDefaultTypes = await db.ReportTemplates
            .AsNoTracking()
            .Where(t => t.BranchId == null && t.IsActive && t.IsDefault)
            .Select(t => t.DocumentType)
            .ToListAsync(ct);
        var defaultTypeSet = existingDefaultTypes.ToHashSet();

        var inserted = 0;
        var skipped = 0;

        foreach (var sys in systemTemplates)
        {
            if (existingSourceSet.Contains(sys.Id))
            {
                skipped++;
                continue;
            }

            var makeDefault = sys.IsDefaultForType && defaultTypeSet.Add(sys.DocumentType);
            var copy = ReportTemplate.CreateFromSystemTemplate(sys, makeDefault, nowUtc);
            db.ReportTemplates.Add(copy);
            existingSourceSet.Add(sys.Id);
            inserted++;
        }

        return (inserted, skipped);
    }
}
