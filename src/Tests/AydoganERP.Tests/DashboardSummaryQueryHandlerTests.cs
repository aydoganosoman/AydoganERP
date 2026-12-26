using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Application.Features.Dashboard.Queries.GetDashboardSummary;
using EInvoice.Infrastructure.Data;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;

namespace AydoganERP.Tests;

public class DashboardSummaryQueryHandlerTests
{
    [Fact]
    public async Task Handle_ForwardsCashOverview_WhenFinanceReadPermissionIsPresent()
    {
        await using var db = CreateDbContext();
        var cashOverview = new FinanceCashOverview(
            [new FinanceAccountCurrencyBalance("TRY", 2, 15000m)],
            TotalReceivablesTry: 8000m,
            TotalPayablesTry: 3500m,
            OverdueReceivablesTry: 1200m,
            OverduePayablesTry: 500m
        );

        var reader = new StubFinanceDashboardReader(
            new FinanceDashboard(
                DraftSalesInvoices: 3,
                ThisMonthSales: new FinancePeriodTotals(2, 5000m, [new FinanceCurrencyTotal("TRY", 2, 5000m)]),
                ThisMonthPurchases: FinancePeriodTotals.Empty,
                Monthly: [],
                RecentOutgoing: [],
                CashOverview: cashOverview
            )
        );

        var user = new StubCurrentUserService(new HashSet<string> { "finance.read" });
        var handler = new GetDashboardSummaryQueryHandler(db, reader, user, TimeProvider.System);

        var summary = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.Equal(3, summary.DraftInvoices);
        Assert.NotNull(summary.CashOverview);
        Assert.Equal(cashOverview, summary.CashOverview);
    }

    [Fact]
    public async Task Handle_ReturnsNullCashOverview_WhenFinanceReadPermissionIsMissing()
    {
        await using var db = CreateDbContext();
        var reader = new StubFinanceDashboardReader(
            new FinanceDashboard(
                DraftSalesInvoices: 3,
                ThisMonthSales: FinancePeriodTotals.Empty,
                ThisMonthPurchases: FinancePeriodTotals.Empty,
                Monthly: [],
                RecentOutgoing: [],
                CashOverview: new FinanceCashOverview([], 100m, 50m, 10m, 5m)
            )
        );

        var user = new StubCurrentUserService(new HashSet<string> { "einvoice.read" });
        var handler = new GetDashboardSummaryQueryHandler(db, reader, user, TimeProvider.System);

        var summary = await handler.Handle(new GetDashboardSummaryQuery(), CancellationToken.None);

        Assert.Null(summary.DraftInvoices);
        Assert.Null(summary.CashOverview);
        Assert.False(reader.WasCalled);
    }

    private static EInvoiceDbContext CreateDbContext()
    {
        var tenant = new FixedTenantContext(Guid.NewGuid(), Guid.NewGuid());
        var options = new DbContextOptionsBuilder<EInvoiceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new EInvoiceDbContext(options, tenant);
    }

    private sealed class StubFinanceDashboardReader(FinanceDashboard dashboard) : IFinanceDashboardReader
    {
        public bool WasCalled { get; private set; }

        public Task<FinanceDashboard> GetAsync(DateOnly today, int recentCount, CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            return Task.FromResult(dashboard);
        }
    }

    private sealed class StubCurrentUserService(IReadOnlySet<string> permissions) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@example.com";
        public Guid? UserId => Guid.NewGuid();
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions => permissions;
        public IReadOnlySet<string> TenantPermissions => new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private sealed class FixedTenantContext(Guid tenantId, Guid companyId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? CompanyId { get; } = companyId;
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; } = true;

        public void SetTenant(Guid id) { }

        public void SetCompany(Guid id) { }

        public void SetBranch(Guid id) { BranchId = id; IsAllBranchesScope = false; }

        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }
}
