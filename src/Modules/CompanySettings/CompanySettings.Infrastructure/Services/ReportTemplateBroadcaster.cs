using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.ReportTemplates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;

namespace CompanySettings.Infrastructure.Services;

public sealed class ReportTemplateBroadcaster(
    ITenantDirectory tenantDirectory,
    IServiceScopeFactory scopeFactory)
    : IReportTemplateBroadcaster
{
    public async Task<ReportTemplateSyncResultDto> SyncDefaultsToAllCompaniesAsync(
        IReadOnlyList<Guid>? tenantIds,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var result = await ExecuteAcrossCompaniesAsync(
            tenantIds,
            async (db, ct) =>
            {
                var (inserted, skipped) = await ReportTemplateSeeder.SeedMissingAsync(db, nowUtc, ct);
                return (inserted, 0, skipped);
            },
            cancellationToken);

        return new ReportTemplateSyncResultDto(
            result.CompaniesProcessed,
            result.TemplatesCreated,
            result.TemplatesSkipped);
    }

    public async Task<ReportTemplateBroadcastResultDto> BroadcastTemplateAsync(
        Guid systemTemplateId,
        IReadOnlyList<Guid>? tenantIds,
        bool overwriteExistingSystemCopies,
        CancellationToken cancellationToken = default)
    {
        SystemReportTemplate systemTemplate;
        await using (var catalogScope = scopeFactory.CreateAsyncScope())
        {
            var catalogDb = catalogScope.ServiceProvider.GetRequiredService<ICompanySettingsDbContext>();
            systemTemplate = await catalogDb.SystemReportTemplates
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == systemTemplateId, cancellationToken)
                ?? throw new NotFoundException(nameof(SystemReportTemplate), systemTemplateId);
        }

        Guard.Against(!systemTemplate.IsActive, "Pasif bir sistem şablonu şirketlere dağıtılamaz.");

        var nowUtc = DateTime.UtcNow;

        return await ExecuteAcrossCompaniesAsync(
            tenantIds,
            async (db, ct) =>
            {
                var existing = await db.ReportTemplates
                    .FirstOrDefaultAsync(
                        t => t.SourceSystemTemplateId == systemTemplate.Id && t.IsSystem,
                        ct);

                if (existing is null)
                {
                    var hasCompanyDefault = await db.ReportTemplates
                        .AsNoTracking()
                        .AnyAsync(t =>
                            t.DocumentType == systemTemplate.DocumentType
                            && t.BranchId == null
                            && t.IsActive
                            && t.IsDefault,
                            ct);

                    var makeDefault = systemTemplate.IsDefaultForType && !hasCompanyDefault;
                    db.ReportTemplates.Add(
                        ReportTemplate.CreateFromSystemTemplate(systemTemplate, makeDefault, nowUtc));
                    return (1, 0, 0);
                }

                if (!overwriteExistingSystemCopies)
                {
                    return (0, 0, 1);
                }

                existing.OverwriteFromSystem(systemTemplate, nowUtc);
                return (0, 1, 0);
            },
            cancellationToken);
    }

    private async Task<ReportTemplateBroadcastResultDto> ExecuteAcrossCompaniesAsync(
        IReadOnlyList<Guid>? tenantIds,
        Func<ICompanySettingsDbContext, CancellationToken, Task<(int Inserted, int Updated, int Skipped)>> action,
        CancellationToken cancellationToken)
    {
        var companies = await tenantDirectory.GetAllActiveCompaniesAsync(cancellationToken);
        if (tenantIds is { Count: > 0 })
        {
            var tenantSet = tenantIds.ToHashSet();
            companies = companies.Where(c => tenantSet.Contains(c.TenantId)).ToList();
        }

        var inserted = 0;
        var updated = 0;
        var skipped = 0;

        foreach (var target in companies)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext.SetTenant(target.TenantId);
            tenantContext.SetCompany(target.CompanyId);

            var db = scope.ServiceProvider.GetRequiredService<ICompanySettingsDbContext>();
            await using var tx = db.Database.IsRelational()
                ? await db.Database.BeginTransactionAsync(cancellationToken)
                : null;

            var delta = await action(db, cancellationToken);
            if (delta.Inserted > 0 || delta.Updated > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
            }

            if (tx is not null)
            {
                await tx.CommitAsync(cancellationToken);
            }

            inserted += delta.Inserted;
            updated += delta.Updated;
            skipped += delta.Skipped;
        }

        return new ReportTemplateBroadcastResultDto(companies.Count, inserted, updated, skipped);
    }
}
