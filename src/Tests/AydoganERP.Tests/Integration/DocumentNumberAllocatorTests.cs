using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using CompanySettings.Infrastructure.Data;
using CompanySettings.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using CompanySettings.Contracts.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace AydoganERP.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class DocumentNumberAllocatorTests
{
    private readonly PostgresFixture _fixture;
    private readonly DocumentNumberAllocator _allocator = new();

    public DocumentNumberAllocatorTests(PostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Numbers_FollowGibLayout_AndIncrease()
    {
        var company = await SeedCompanyWithSeriesAsync("ABC");

        Assert.Equal("ABC2026000000001", await AllocateCommittedAsync(company, 2026));
        Assert.Equal("ABC2026000000002", await AllocateCommittedAsync(company, 2026));
    }

    [Fact]
    public async Task Sequence_RestartsEachYear()
    {
        var company = await SeedCompanyWithSeriesAsync("YIL");
        await AllocateCommittedAsync(company, 2026);
        await AllocateCommittedAsync(company, 2026);

        Assert.Equal("YIL2027000000001", await AllocateCommittedAsync(company, 2027));
        Assert.Equal("YIL2026000000003", await AllocateCommittedAsync(company, 2026));
    }

    [Fact]
    public async Task RolledBackDocument_GivesItsNumberBack()
    {
        var company = await SeedCompanyWithSeriesAsync("GRI");
        await AllocateCommittedAsync(company, 2026);

        await using (var db = CreateContext(company))
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            Assert.Equal("GRI2026000000002", await _allocator.AllocateAsync(DocumentType.EInvoice, 2026, transaction.GetDbTransaction()));
            await transaction.RollbackAsync();
        }

        Assert.Equal("GRI2026000000002", await AllocateCommittedAsync(company, 2026));
    }

    [Fact]
    public async Task ConcurrentCallers_NeverShareANumber_AndLeaveNoGaps()
    {
        var company = await SeedCompanyWithSeriesAsync("PAR");

        var numbers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => AllocateCommittedAsync(company, 2026)));

        var sequences = numbers.Select(n => long.Parse(n[7..])).Order().ToList();
        Assert.Equal(Enumerable.Range(1, 20).Select(i => (long)i), sequences);
    }

    [Fact]
    public async Task Companies_HaveIndependentCounters_AndCannotUseEachOthersSeries()
    {
        var first = await SeedCompanyWithSeriesAsync("BIR");
        var second = await SeedCompanyWithSeriesAsync("IKI");
        await AllocateCommittedAsync(first, 2026);
        await AllocateCommittedAsync(first, 2026);

        Assert.Equal("IKI2026000000001", await AllocateCommittedAsync(second, 2026));
        await Assert.ThrowsAsync<ValidationException>(() => AllocateCommittedAsync(second, 2026, first.SeriesId));
    }

    [Fact]
    public async Task NamedSeries_IsUsedInsteadOfDefault()
    {
        var company = await SeedCompanyWithSeriesAsync("VAR");
        var other = Guid.NewGuid();
        await SeedSeriesAsync(company, other, "OZL", isDefault: false);

        Assert.Equal("OZL2026000000001", await AllocateCommittedAsync(company, 2026, other));
        Assert.Equal("VAR2026000000001", await AllocateCommittedAsync(company, 2026));
    }

    [Fact]
    public async Task InactiveOrMissingSeries_IsRejected()
    {
        var company = await SeedCompanyWithSeriesAsync("PAS");
        await PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection,
            $"""UPDATE company_settings.document_series SET "IsActive" = false WHERE "Id" = '{company.SeriesId}'""");

        await Assert.ThrowsAsync<ValidationException>(() => AllocateCommittedAsync(company, 2026));
        await Assert.ThrowsAsync<ValidationException>(() => AllocateCommittedAsync(company with { CompanyId = Guid.NewGuid() }, 2026));
    }

    [Fact]
    public async Task ExhaustedSeries_IsRejected()
    {
        var company = await SeedCompanyWithSeriesAsync("SON");
        await PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection, $"""
            INSERT INTO company_settings.document_series_counters ("SeriesId", "Year", "LastNumber", "TenantId", "CompanyId")
            VALUES ('{company.SeriesId}', 2026, 999999999, '{company.TenantId}', '{company.CompanyId}')
            """);

        await Assert.ThrowsAsync<ValidationException>(() => AllocateCommittedAsync(company, 2026));
    }

    private async Task<string> AllocateCommittedAsync(TestCompany company, int year, Guid? seriesId = null)
    {
        await using var db = CreateContext(company);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var number = await _allocator.AllocateAsync(DocumentType.EInvoice, year, transaction.GetDbTransaction(), seriesId);
        await transaction.CommitAsync();
        return number;
    }

    private CompanySettingsDbContext CreateContext(TestCompany company)
    {
        var options = new DbContextOptionsBuilder<CompanySettingsDbContext>().UseNpgsql(_fixture.AppConnection).Options;
        return new CompanySettingsDbContext(options, new FixedContext(company.TenantId, company.CompanyId));
    }

    private async Task<TestCompany> SeedCompanyWithSeriesAsync(string prefix)
    {
        var company = new TestCompany(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await SeedSeriesAsync(company, company.SeriesId, prefix, isDefault: true);
        return company;
    }

    private Task SeedSeriesAsync(TestCompany company, Guid seriesId, string prefix, bool isDefault) =>
        PostgresFixture.ExecuteAsync(_fixture.AppAdminConnection, $"""
            INSERT INTO company_settings.document_series ("Id", "TenantId", "CompanyId", "DocumentType", "Prefix", "IsDefault", "IsActive")
            VALUES ('{seriesId}', '{company.TenantId}', '{company.CompanyId}', 0, '{prefix}', {isDefault}, true)
            """);

    private sealed record TestCompany(Guid TenantId, Guid CompanyId, Guid SeriesId);

    private sealed class FixedContext : ITenantContext
    {
        public FixedContext(Guid tenantId, Guid companyId)
        {
            TenantId = tenantId;
            CompanyId = companyId;
        }

        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }
}
