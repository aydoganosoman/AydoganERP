using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Application.Abstractions;
using CompanySettings.Application.Features.VatRates.Dtos;
using CompanySettings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TenantManagement.Contracts;

namespace CompanySettings.Infrastructure.Services;

public sealed class CompanyVatRateBroadcaster(
    ITenantDirectory tenantDirectory,
    IServiceScopeFactory scopeFactory)
    : ICompanyVatRateBroadcaster
{
    public Task<VatRateBroadcastResultDto> SyncDefaultsToAllCompaniesAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default) =>
        ExecuteAcrossCompaniesAsync(
            tenantId,
            async (db, ct) =>
            {
                var existingCodes = await db.VatRates
                    .Select(v => v.Code)
                    .ToListAsync(ct);
                var existingSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
                var hasDefault = await db.VatRates.AnyAsync(v => v.IsDefault, ct);

                var inserted = 0;
                var skipped = 0;
                foreach (var rate in CompanyVatRate.CreateDefaults())
                {
                    if (existingSet.Contains(rate.Code))
                    {
                        skipped++;
                        continue;
                    }

                    if (rate.IsDefault && hasDefault)
                    {
                        rate.UnsetDefault();
                    }

                    if (rate.IsDefault)
                    {
                        hasDefault = true;
                    }

                    db.VatRates.Add(rate);
                    inserted++;
                }

                return (inserted, 0, skipped);
            },
            cancellationToken);

    public Task<VatRateBroadcastResultDto> BroadcastVatRateAsync(
        BroadcastVatRateRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = CompanyVatRate.NormalizeCode(request.Code);

        // Validate domain invariants upfront before mutating any company.
        _ = new CompanyVatRate(
            Guid.NewGuid(),
            normalizedCode,
            request.Name,
            request.Rate,
            request.OkcDepartmentNo,
            request.IsDefault,
            request.IsActive,
            request.SortOrder);

        return ExecuteAcrossCompaniesAsync(
            request.TenantId,
            async (db, ct) =>
            {
                var existing = await db.VatRates
                    .FirstOrDefaultAsync(v => v.Code == normalizedCode, ct);

                if (existing is null)
                {
                    var makeDefault = request.IsDefault;
                    if (request.IsDefault)
                    {
                        var currentDefaults = await db.VatRates
                            .Where(v => v.IsDefault)
                            .ToListAsync(ct);

                        if (currentDefaults.Count > 0)
                        {
                            if (request.OverwriteExisting)
                            {
                                foreach (var current in currentDefaults)
                                {
                                    current.UnsetDefault();
                                }

                                // Flush unsets before inserting the new default to satisfy the partial unique index.
                                await db.SaveChangesAsync(ct);
                            }
                            else
                            {
                                makeDefault = false;
                            }
                        }
                    }

                    db.VatRates.Add(new CompanyVatRate(
                        Guid.NewGuid(),
                        normalizedCode,
                        request.Name,
                        request.Rate,
                        request.OkcDepartmentNo,
                        makeDefault,
                        request.IsActive,
                        request.SortOrder));

                    return (1, 0, 0);
                }

                if (!request.OverwriteExisting)
                {
                    return (0, 0, 1);
                }

                if (request.IsDefault && !existing.IsDefault)
                {
                    var currentDefaults = await db.VatRates
                        .Where(v => v.Id != existing.Id && v.IsDefault)
                        .ToListAsync(ct);

                    if (currentDefaults.Count > 0)
                    {
                        foreach (var current in currentDefaults)
                        {
                            current.UnsetDefault();
                        }

                        // Flush unsets before promoting this row to satisfy the partial unique index.
                        await db.SaveChangesAsync(ct);
                    }
                }

                existing.Update(
                    normalizedCode,
                    request.Name,
                    request.Rate,
                    request.OkcDepartmentNo,
                    request.IsDefault,
                    request.IsActive,
                    request.SortOrder);

                return (0, 1, 0);
            },
            cancellationToken);
    }

    private async Task<VatRateBroadcastResultDto> ExecuteAcrossCompaniesAsync(
        Guid? tenantId,
        Func<ICompanySettingsDbContext, CancellationToken, Task<(int Inserted, int Updated, int Skipped)>> action,
        CancellationToken cancellationToken)
    {
        var companies = await tenantDirectory.GetAllActiveCompaniesAsync(cancellationToken);
        if (tenantId.HasValue)
        {
            companies = companies.Where(c => c.TenantId == tenantId.Value).ToList();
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

        return new VatRateBroadcastResultDto(companies.Count, inserted, updated, skipped);
    }
}
