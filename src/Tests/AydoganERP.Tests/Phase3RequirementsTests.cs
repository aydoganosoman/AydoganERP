using System.Data.Common;
using System.Linq.Expressions;
using System.Text.Json;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Customers.Application.Abstractions;
using Customers.Application.Features.Customers.Queries.ListCustomers;
using Customers.Domain.Entities;
using Customers.Domain.Enums;
using Customers.Domain.ValueObjects;
using Customers.Infrastructure.Data;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Commands.SetDefaultAccount;
using Finance.Application.Features.Accounts.Commands.UpdateAccount;
using Finance.Application.Features.Accounts.Queries.ListAccounts;
using Finance.Application.Features.Banks.Commands.CreateCompanyBank;
using Finance.Application.Features.Banks.Commands.UpdateCompanyBank;
using Finance.Application.Features.Banks.Queries.GetCompanyBankById;
using Finance.Application.Features.Banks.Queries.ListCompanyBanks;
using Finance.Application.Features.Reports.Queries.GetCustomerProductReport;
using Finance.Application.Features.Reports.Queries.GetCustomerProfitabilityReport;
using Finance.Contracts.Events;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Finance.Infrastructure.Data;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using SystemReference.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Domain.Enums;
using BranchSnapshot = Finance.Domain.Entities.BranchSnapshot;

namespace AydoganERP.Tests;

public class Phase3RequirementsTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void CustomerBalanceSnapshot_IgnoresStaleVersion_AndAppliesNewer()
    {
        var id = Guid.NewGuid();
        var t1 = new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);
        var snap = CustomerBalanceSnapshot.Create(id, 500m, 100m, 400m, "[{\"currency\":\"TRY\",\"debitTotal\":500,\"creditTotal\":100,\"balance\":400}]", 10, t1);

        var appliedStale = snap.Apply(10m, 0m, 10m, "[]", 9, t1.AddMinutes(1));
        Assert.False(appliedStale);
        Assert.Equal(400m, snap.Balance);
        Assert.Equal(10, snap.Version);

        var appliedNew = snap.Apply(700m, 200m, 500m, "[]", 11, t1.AddMinutes(2));
        Assert.True(appliedNew);
        Assert.Equal(700m, snap.DebitTotal);
        Assert.Equal(200m, snap.CreditTotal);
        Assert.Equal(500m, snap.Balance);
        Assert.Equal(11, snap.Version);
    }

    [Fact]
    public async Task ListCustomersQueryHandler_FiltersByCityBalancePartyType_AndSorts()
    {
        var istanbul = Guid.NewGuid();
        var ankara = Guid.NewGuid();

        var c1 = new Customer(Guid.NewGuid(), "C-001", "Zeynep Ticaret", null, null, CustomerType.Customer, PartyType.Entity, TaxInfo.Empty, ContactInfo.Empty, new Address(istanbul, null, null));
        var c2 = new Customer(Guid.NewGuid(), "C-002", "Ali Yılmaz", "Ali", "Yılmaz", CustomerType.Customer, PartyType.Individual, TaxInfo.Empty, ContactInfo.Empty, new Address(ankara, null, null));
        var c3 = new Customer(Guid.NewGuid(), "C-003", "Mehmet A.Ş.", null, null, CustomerType.Supplier, PartyType.Entity, TaxInfo.Empty, ContactInfo.Empty, new Address(istanbul, null, null));

        var db = new InMemoryCustomerDbContext(
            [c1, c2, c3],
            [
                CustomerBalanceSnapshot.Create(c1.Id, 1000m, 200m, 800m, "[{\"currency\":\"TRY\",\"debitTotal\":1000,\"creditTotal\":200,\"balance\":800}]", 1, DateTime.UtcNow),
                CustomerBalanceSnapshot.Create(c2.Id, 100m, 600m, -500m, "[]", 1, DateTime.UtcNow)
            ]);

        var places = new StubPlaceDirectory(new Dictionary<Guid, string> { [istanbul] = "İstanbul", [ankara] = "Ankara" });
        var handler = new ListCustomersQueryHandler(db, places);

        var debitOnly = await handler.Handle(new ListCustomersQuery(BalanceStatus: "debit"), CancellationToken.None);
        Assert.Single(debitOnly.Items);
        Assert.Equal("C-001", debitOnly.Items[0].Code);
        Assert.Equal(800m, debitOnly.Items[0].Balance);
        Assert.NotNull(debitOnly.Items[0].CurrencyBalances);
        Assert.Single(debitOnly.Items[0].CurrencyBalances!);

        var creditOnly = await handler.Handle(new ListCustomersQuery(BalanceStatus: "credit"), CancellationToken.None);
        Assert.Single(creditOnly.Items);
        Assert.Equal("C-002", creditOnly.Items[0].Code);

        var zeroOnly = await handler.Handle(new ListCustomersQuery(BalanceStatus: "zero"), CancellationToken.None);
        Assert.Single(zeroOnly.Items);
        Assert.Equal("C-003", zeroOnly.Items[0].Code);

        var istanbulEntities = await handler.Handle(new ListCustomersQuery(CityId: istanbul, PartyType: PartyType.Entity, SortBy: "balance", SortDesc: true), CancellationToken.None);
        Assert.Equal(["C-001", "C-003"], istanbulEntities.Items.Select(x => x.Code).ToArray());

        var byCityDesc = await handler.Handle(new ListCustomersQuery(SortBy: "cityName", SortDesc: true), CancellationToken.None);
        Assert.Equal("İstanbul", byCityDesc.Items[0].CityName);

        var byNameAsc = await handler.Handle(new ListCustomersQuery(SortBy: "customerName", SortDesc: false), CancellationToken.None);
        Assert.Equal("Ali Yılmaz", byNameAsc.Items[0].CustomerName);
    }

    [Fact]
    public void CustomerBalanceSnapshot_LeftJoin_TranslatesToPostgreSql()
    {
        var tenant = new FixedTenantContext();
        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseNpgsql("Host=127.0.0.1;Database=dryrun")
            .Options;
        using var db = new CustomerDbContext(options, tenant);
        var cityId = Guid.NewGuid();

        var sql = (
            from c in db.Customers.AsNoTracking().Where(c => c.Address.CityId == cityId)
            join s in db.BalanceSnapshots.AsNoTracking() on c.Id equals s.CustomerId into snapshots
            from snap in snapshots.DefaultIfEmpty()
            select new
            {
                c.Id,
                c.Code,
                Balance = snap != null ? snap.Balance : 0m
            })
            .Where(x => x.Balance > 0m)
            .OrderByDescending(x => x.Balance)
            .ToQueryString();

        Assert.Contains("LEFT JOIN", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("customer_balance_snapshots", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FinanceDbContext_SaveChangesAsync_EmitsCustomerBalanceChangedOutboxEvent()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateFinanceDb(tenant);
        var customerId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

        var entry = CustomerLedgerEntry.Create(customerId, now, LedgerDirection.Debit, MoneyAmount.Create(100m, "USD", 35m), LedgerSourceType.Invoice);
        entry.BranchId = tenant.BranchId!.Value;
        var balance = CustomerBalance.Create(customerId, "USD", now);
        balance.Apply(LedgerDirection.Debit, 100m, now);

        db.CustomerLedgerEntries.Add(entry);
        db.CustomerBalances.Add(balance);
        await db.SaveChangesAsync();

        var outbox = await db.OutboxMessages.AsNoTracking()
            .Where(m => m.EventType.Contains(nameof(CustomerBalanceChangedIntegrationEvent)))
            .SingleAsync();

        var payload = JsonSerializer.Deserialize<CustomerBalanceChangedIntegrationEvent>(outbox.Payload);
        Assert.NotNull(payload);
        Assert.Equal(customerId, payload!.CustomerId);
        Assert.Equal(3500m, payload.DebitTotal);
        Assert.Equal(0m, payload.CreditTotal);
        Assert.Equal(3500m, payload.Balance);
        var usd = Assert.Single(payload.CurrencyBalances);
        Assert.Equal("USD", usd.Currency);
        Assert.Equal(100m, usd.Balance);
    }

    [Fact]
    public async Task CompanyBanks_CrudFiltersSortingAndSubAccountCounts_Work()
    {
        var tenant = new FixedTenantContext();
        await using var rawDb = CreateFinanceDb(tenant);
        var db = new TestFinanceDbContext(rawDb);

        var createHandler = new CreateCompanyBankCommandHandler(db);
        var akbank = await createHandler.Handle(new CreateCompanyBankCommand("0046", "Akbank", BranchName: "Merkez", OfficerName: "Ayşe Demir", CreditLimit: 100000m, PosLimit: 50000m), CancellationToken.None);
        var ziraat = await createHandler.Handle(new CreateCompanyBankCommand("0010", "Ziraat Bankası", IsActive: false), CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() =>
            createHandler.Handle(new CreateCompanyBankCommand("0046", "Akbank Tekrar"), CancellationToken.None));

        var updateHandler = new UpdateCompanyBankCommandHandler(db);
        var updated = await updateHandler.Handle(new UpdateCompanyBankCommand(akbank.Id, "Akbank T.A.Ş.", BranchName: "Kadıköy", CreditLimit: 250000m, PosLimit: 75000m, IsActive: true), CancellationToken.None);
        Assert.Equal("Akbank T.A.Ş.", updated.BankName);
        Assert.Equal(250000m, updated.CreditLimit);

        // Attach sub-accounts by BankProfileId and fallback BankCode.
        var a1 = FinancialAccount.Create("Vadesiz TRY", FinancialAccountType.Bank, "TRY", bankProfileId: akbank.Id);
        var a2 = FinancialAccount.Create("POS 1", FinancialAccountType.Pos, "TRY", bankCode: "0046");
        var a3 = FinancialAccount.Create("Kurumsal Kart", FinancialAccountType.CreditCard, "TRY", bankProfileId: akbank.Id);
        var a4 = FinancialAccount.Create("Tahsil Çek", FinancialAccountType.CheckCollection, "TRY", bankProfileId: akbank.Id);
        var a5 = FinancialAccount.Create("Teminat Çek", FinancialAccountType.CheckCollateral, "TRY", bankCode: "0046");
        rawDb.FinancialAccounts.AddRange(a1, a2, a3, a4, a5);
        await rawDb.SaveChangesAsync();

        var getHandler = new GetCompanyBankByIdQueryHandler(db);
        var detail = await getHandler.Handle(new GetCompanyBankByIdQuery(akbank.Id), CancellationToken.None);
        Assert.Equal(1, detail.BankAccountCount);
        Assert.Equal(1, detail.PosCount);
        Assert.Equal(1, detail.CreditCardCount);
        Assert.Equal(2, detail.CheckAccountCount);
        Assert.Equal(5, detail.TotalSubAccountCount);

        var listHandler = new ListCompanyBanksQueryHandler(db);
        var activeOnly = await listHandler.Handle(new ListCompanyBanksQuery(IsActive: true), CancellationToken.None);
        Assert.Single(activeOnly);
        Assert.Equal("0046", activeOnly[0].BankCode);

        var byQuery = await listHandler.Handle(new ListCompanyBanksQuery(Q: "ziraat"), CancellationToken.None);
        Assert.Single(byQuery);
        Assert.Equal(ziraat.Id, byQuery[0].Id);

        var byCodeAsc = await listHandler.Handle(new ListCompanyBanksQuery(SortBy: "bankCode", SortDesc: false), CancellationToken.None);
        Assert.Equal(["0010", "0046"], byCodeAsc.Select(b => b.BankCode).ToArray());

        var byNameDesc = await listHandler.Handle(new ListCompanyBanksQuery(SortBy: "bankName", SortDesc: true), CancellationToken.None);
        Assert.Equal(["0010", "0046"], byNameDesc.Select(b => b.BankCode).ToArray());
    }

    [Fact]
    public async Task BranchCashAccountPairing_UpdatesBranchEnforcesSingleDefault_AndListsWithBranchNames()
    {
        var tenant = new FixedTenantContext();
        tenant.SetAllBranchesScope();
        await using var rawDb = CreateFinanceDb(tenant);
        var db = new TestFinanceDbContext(rawDb);
        var user = new TestCurrentUser();

        var b1 = Guid.NewGuid();
        var b2 = Guid.NewGuid();
        rawDb.BranchSnapshots.AddRange(
            new BranchSnapshot(b1, tenant.TenantId!.Value, tenant.CompanyId!.Value, "MRK", "Merkez Şube", true, true, 1, DateTime.UtcNow),
            new BranchSnapshot(b2, tenant.TenantId!.Value, tenant.CompanyId!.Value, "IST", "İstanbul Şube", false, true, 1, DateTime.UtcNow));

        var bankProfile = CompanyBank.Create("0046", "Akbank");
        rawDb.CompanyBanks.Add(bankProfile);

        var cash1 = FinancialAccount.Create("Kasa 1", FinancialAccountType.Cash, "TRY", openingBalance: 100m);
        cash1.BranchId = b1;
        var cash2 = FinancialAccount.Create("Kasa 2", FinancialAccountType.Cash, "TRY", openingBalance: 500m);
        cash2.BranchId = b1;
        var inactiveCash = FinancialAccount.Create("Pasif Kasa", FinancialAccountType.Cash, "TRY");
        inactiveCash.BranchId = b1;
        inactiveCash.SetActive(false);

        rawDb.FinancialAccounts.AddRange(cash1, cash2, inactiveCash);
        await rawDb.SaveChangesAsync();

        var setDefaultHandler = new SetDefaultAccountCommandHandler(db, user, tenant);
        var d1 = await setDefaultHandler.Handle(new SetDefaultAccountCommand(cash1.Id), CancellationToken.None);
        Assert.True(d1.IsDefault);
        Assert.Equal("MRK", d1.BranchCode);

        var d2 = await setDefaultHandler.Handle(new SetDefaultAccountCommand(cash2.Id), CancellationToken.None);
        Assert.True(d2.IsDefault);
        Assert.False((await rawDb.FinancialAccounts.FindAsync(cash1.Id))!.IsDefault);

        await Assert.ThrowsAsync<DomainException>(() =>
            setDefaultHandler.Handle(new SetDefaultAccountCommand(inactiveCash.Id), CancellationToken.None));

        var updateHandler = new UpdateAccountCommandHandler(db, user, tenant);
        var moved = await updateHandler.Handle(new UpdateAccountCommand(cash1.Id, "Kasa 1 (IST)", BranchId: b2, BankProfileId: bankProfile.Id), CancellationToken.None);
        Assert.Equal(b2, moved.BranchId);
        Assert.Equal("IST", moved.BranchCode);
        Assert.Equal("İstanbul Şube", moved.BranchName);
        Assert.Equal(bankProfile.Id, moved.BankProfileId);

        var listHandler = new ListAccountsQueryHandler(db);
        var defaultsOnly = await listHandler.Handle(new ListAccountsQuery(IsDefault: true), CancellationToken.None);
        Assert.Single(defaultsOnly);
        Assert.Equal(cash2.Id, defaultsOnly[0].Id);

        var sortedByBranch = await listHandler.Handle(new ListAccountsQuery(SortBy: "branchName", SortDesc: false), CancellationToken.None);
        Assert.Equal(b2, sortedByBranch[0].BranchId);

        var sortedByBalanceDesc = await listHandler.Handle(new ListAccountsQuery(SortBy: "currentBalance", SortDesc: true), CancellationToken.None);
        Assert.Equal(cash2.Id, sortedByBalanceDesc[0].Id);

        var branch = Branch.Create(Guid.NewGuid(), tenant.TenantId!.Value, tenant.CompanyId!.Value, "S01", new BranchData("Ankara Şube", DefaultCashAccountId: cash1.Id));
        Assert.Equal(cash1.Id, branch.DefaultCashAccountId);
        branch.Update(new BranchData("Ankara Şube", DefaultCashAccountId: cash2.Id));
        Assert.Equal(cash2.Id, branch.DefaultCashAccountId);
    }

    [Fact]
    public async Task CustomerProductAndProfitabilityReports_DeduplicateConvertedReceipts_AndComputeCogs()
    {
        var tenant = new FixedTenantContext();
        await using var rawDb = CreateFinanceDb(tenant);
        var db = new TestFinanceDbContext(rawDb);

        var customerId = Guid.NewGuid();
        var w1 = Guid.NewGuid();
        var w2 = Guid.NewGuid();
        var prodA = Guid.NewGuid();
        var prodB = Guid.NewGuid();
        var date = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

        // Outgoing sales invoice in USD (ExchangeRate = 35): 10 * prodA @ 20 USD = 200 USD net
        var saleInv = Invoice.Create(InvoiceType.Outgoing, new InvoiceHeader(
            date, customerId, InvoiceParty.Empty, Currency: "USD", ExchangeRate: 35m, WarehouseId: w1));
        saleInv.BranchId = tenant.BranchId!.Value;
        saleInv.ReplaceLines([new InvoiceLineData(prodA, "Ürün A", 10m, 20m, 0m, "SKU-A", "C62")]);
        saleInv.Issue("FAT-USD-1");

        // Incoming sales return invoice in USD: 2 * prodA @ 20 USD = 40 USD net
        var retInv = Invoice.Create(InvoiceType.Incoming, new InvoiceHeader(
            date.AddDays(1), customerId, InvoiceParty.Empty, Kind: InvoiceKind.Return, ReturnInvoiceNumber: "FAT-USD-1", ReturnInvoiceDate: date, Currency: "USD", ExchangeRate: 35m, WarehouseId: w1));
        retInv.BranchId = tenant.BranchId!.Value;
        retInv.ReplaceLines([new InvoiceLineData(prodA, "Ürün A", 2m, 20m, 0m, "SKU-A", "C62")]);
        retInv.Issue("IADE-USD-1");

        // Posted unconverted sales receipt in w2: 5 * prodB @ 100 TRY = 500 TRY net
        var unconvertedRec = CommercialReceipt.Create(CommercialReceiptType.Sales, new CommercialReceiptHeader(
            date, CustomerId: customerId, CustomerName: "Cari", Currency: "TRY", WarehouseId: w2));
        unconvertedRec.BranchId = tenant.BranchId!.Value;
        unconvertedRec.ReplaceLines([new CommercialReceiptLineData(prodB, "Ürün B", 5m, 100m, 20m, "SKU-B", "C62")]);
        unconvertedRec.Post("FIS-001", date);

        // Posted CONVERTED sales receipt (must be excluded to avoid double-counting)
        var convertedRec = CommercialReceipt.Create(CommercialReceiptType.Sales, new CommercialReceiptHeader(
            date, CustomerId: customerId, CustomerName: "Cari", Currency: "USD", WarehouseId: w1));
        convertedRec.BranchId = tenant.BranchId!.Value;
        convertedRec.ReplaceLines([new CommercialReceiptLineData(prodA, "Ürün A", 99m, 20m, 0m, "SKU-A", "C62")]);
        convertedRec.Post("FIS-002", date);
        convertedRec.MarkConverted(saleInv.Id, date);

        rawDb.Invoices.AddRange(saleInv, retInv);
        rawDb.CommercialReceipts.AddRange(unconvertedRec, convertedRec);
        await rawDb.SaveChangesAsync();

        var prodReportHandler = new GetCustomerProductReportQueryHandler(db);
        var sold = await prodReportHandler.Handle(new GetCustomerProductReportQuery(customerId, CustomerProductReportType.Sold, SortBy: "totalQuantity", SortDesc: true), CancellationToken.None);
        Assert.Equal(2, sold.TotalCount);
        Assert.Equal("SKU-A", sold.Items[0].Sku);
        Assert.Equal(10m, sold.Items[0].TotalQuantity); // 99 from converted receipt excluded
        Assert.Equal(5m, sold.Items[1].TotalQuantity);

        var soldW1 = await prodReportHandler.Handle(new GetCustomerProductReportQuery(customerId, CustomerProductReportType.Sold, WarehouseId: w1), CancellationToken.None);
        Assert.Single(soldW1.Items);
        Assert.Equal(prodA, soldW1.Items[0].ProductId);

        var salesReturns = await prodReportHandler.Handle(new GetCustomerProductReportQuery(customerId, CustomerProductReportType.SalesReturn), CancellationToken.None);
        Assert.Single(salesReturns.Items);
        Assert.Equal(2m, salesReturns.Items[0].TotalQuantity);

        // Cost reader: prodA has movement unit cost 350 TRY (= 10 USD at rate 35) for saleInv, falls back to 350 TRY for retInv;
        // prodB has no movement cost so falls back to PurchasePrice = 60 TRY.
        var costReader = new StubProductCostReader(
            new Dictionary<ProductDocumentCostKey, decimal>
            {
                [new ProductDocumentCostKey("Invoice", saleInv.Id, prodA)] = 350m
            },
            new Dictionary<Guid, decimal>
            {
                [prodA] = 350m,
                [prodB] = 60m
            });

        var profitHandler = new GetCustomerProfitabilityReportQueryHandler(db, costReader);
        var byCurrency = await profitHandler.Handle(new GetCustomerProfitabilityReportQuery(customerId, GroupBy: "currency"), CancellationToken.None);
        Assert.Equal(2, byCurrency.Count);

        var tryRow = byCurrency.Single(x => x.Currency == "TRY");
        Assert.Equal(500m, tryRow.GrossSales);
        Assert.Equal(0m, tryRow.SalesReturns);
        Assert.Equal(300m, tryRow.CostOfGoodsSold); // 5 * 60
        Assert.Equal(200m, tryRow.GrossProfit);
        Assert.Equal(40m, tryRow.GrossMarginPercent);

        var usdRow = byCurrency.Single(x => x.Currency == "USD");
        Assert.Equal(200m, usdRow.GrossSales);
        Assert.Equal(40m, usdRow.SalesReturns);
        Assert.Equal(160m, usdRow.NetSales);
        Assert.Equal(80m, usdRow.CostOfGoodsSold); // (10 - 2) * (350 / 35)
        Assert.Equal(80m, usdRow.GrossProfit);
        Assert.Equal(50m, usdRow.GrossMarginPercent);

        var byProduct = await profitHandler.Handle(new GetCustomerProfitabilityReportQuery(customerId, GroupBy: "product", SortBy: "grossProfit", SortDesc: true), CancellationToken.None);
        Assert.Equal(2, byProduct.Count);
        Assert.Equal(prodB, byProduct[0].ProductId);
        Assert.Equal(prodA, byProduct[1].ProductId);
    }

    private static FinanceDbContext CreateFinanceDb(ITenantContext tenant) =>
        new(new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, tenant);

    private sealed class InMemoryCustomerDbContext(
        List<Customer> customers,
        List<CustomerBalanceSnapshot> snapshots) : ICustomerDbContext
    {
        public DbSet<Customer> Customers { get; } = new TestAsyncDbSet<Customer>(customers);
        public DbSet<CustomerDocument> Documents { get; } = new TestAsyncDbSet<CustomerDocument>([]);
        public DbSet<CustomerBalanceSnapshot> BalanceSnapshots { get; } = new TestAsyncDbSet<CustomerBalanceSnapshot>(snapshots);
        public DatabaseFacade Database => throw new NotSupportedException();
        public DbTransaction? CurrentDbTransaction => null;
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class TestAsyncDbSet<T> : DbSet<T>, IQueryable<T>, IAsyncEnumerable<T> where T : class
    {
        private readonly IQueryable<T> _queryable;

        public TestAsyncDbSet(IEnumerable<T> items)
        {
            _queryable = items.AsQueryable();
        }

        public override IEntityType EntityType => null!;
        Type IQueryable.ElementType => _queryable.ElementType;
        Expression IQueryable.Expression => _queryable.Expression;
        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(_queryable.Provider);

        public override IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            new TestAsyncEnumerator<T>(_queryable.GetEnumerator());

        IAsyncEnumerator<T> IAsyncEnumerable<T>.GetAsyncEnumerator(CancellationToken cancellationToken) =>
            new TestAsyncEnumerator<T>(_queryable.GetEnumerator());
    }

    private sealed class TestAsyncQueryProvider<TEntity>(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<TEntity>(expression);
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new TestAsyncEnumerable<TElement>(expression);
        public object? Execute(Expression expression) => inner.Execute(expression);
        public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments()[0];
            var executeMethod = typeof(IQueryProvider).GetMethods()
                .Single(m => m.Name == nameof(IQueryProvider.Execute) && m.IsGenericMethod)
                .MakeGenericMethod(resultType);
            var executionResult = executeMethod.Invoke(inner, [expression]);
            return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(resultType)
                .Invoke(null, [executionResult])!;
        }
    }

    private sealed class TestAsyncEnumerable<T>(Expression expression)
        : EnumerableQuery<T>(expression), IAsyncEnumerable<T>, IQueryable<T>
    {
        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);

        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
            new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());
    }

    private sealed class TestAsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;
        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(inner.MoveNext());
        public ValueTask DisposeAsync()
        {
            inner.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FixedTenantContext : ITenantContext
    {
        public Guid? TenantId { get; } = Guid.NewGuid();
        public Guid? CompanyId { get; } = Guid.NewGuid();
        public Guid? BranchId { get; private set; } = Guid.NewGuid();
        public bool IsAllBranchesScope { get; private set; }

        public void SetTenant(Guid tenantId) { }
        public void SetCompany(Guid companyId) { }
        public void SetBranch(Guid branchId)
        {
            BranchId = branchId;
            IsAllBranchesScope = false;
        }
        public void SetAllBranchesScope()
        {
            BranchId = null;
            IsAllBranchesScope = true;
        }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "admin@test.local";
        public Guid? UserId => Guid.NewGuid();
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions => new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions => new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private sealed class StubPlaceDirectory(IReadOnlyDictionary<Guid, string> map) : IPlaceDirectory
    {
        public Task<PlaceNames> GetNamesAsync(Guid? cityId, Guid? districtId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PlaceNames(
                cityId.HasValue ? map.GetValueOrDefault(cityId.Value) : null,
                districtId.HasValue ? map.GetValueOrDefault(districtId.Value) : null));

        public Task<IReadOnlyDictionary<Guid, string>> GetPlaceNamesAsync(IEnumerable<Guid> placeIds, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, string>>(
                placeIds.Distinct().Where(map.ContainsKey).ToDictionary(id => id, id => map[id]));
    }

    private sealed class StubProductCostReader(
        IReadOnlyDictionary<ProductDocumentCostKey, decimal> movementCosts,
        IReadOnlyDictionary<Guid, decimal> purchasePrices) : IProductCostReader
    {
        public Task<ProductCostLookupResult> GetUnitCostsAsync(
            IReadOnlyCollection<(string SourceType, Guid SourceId)> documents,
            IReadOnlyCollection<Guid> productIds,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ProductCostLookupResult(movementCosts, purchasePrices));
    }

    private sealed class TestFinanceDbContext(FinanceDbContext inner) : IFinanceDbContext
    {
        public DbSet<Invoice> Invoices => inner.Invoices;
        public DbSet<InvoiceLine> InvoiceLines => inner.InvoiceLines;
        public DbSet<Despatch> Despatches => inner.Despatches;
        public DbSet<DespatchLine> DespatchLines => inner.DespatchLines;
        public DbSet<Driver> Drivers => inner.Drivers;
        public DbSet<Vehicle> Vehicles => inner.Vehicles;
        public DbSet<SupplierProduct> SupplierProducts => inner.SupplierProducts;
        public DbSet<CompanyBank> CompanyBanks => inner.CompanyBanks;
        public DbSet<FinancialAccount> FinancialAccounts => inner.FinancialAccounts;
        public DbSet<CustomerLedgerEntry> CustomerLedgerEntries => inner.CustomerLedgerEntries;
        public DbSet<CustomerBalance> CustomerBalances => inner.CustomerBalances;
        public DbSet<FinancialTransaction> FinancialTransactions => inner.FinancialTransactions;
        public DbSet<AccountMovement> AccountMovements => inner.AccountMovements;
        public DbSet<PaymentAllocation> PaymentAllocations => inner.PaymentAllocations;
        public DbSet<CheckNote> CheckNotes => inner.CheckNotes;
        public DbSet<CheckNoteHistory> CheckNoteHistories => inner.CheckNoteHistories;
        public DbSet<CommercialReceipt> CommercialReceipts => inner.CommercialReceipts;
        public DbSet<CommercialReceiptLine> CommercialReceiptLines => inner.CommercialReceiptLines;
        public DbSet<CommercialReceiptPayment> CommercialReceiptPayments => inner.CommercialReceiptPayments;
        public DbSet<CommercialReceiptSequence> CommercialReceiptSequences => inner.CommercialReceiptSequences;
        public DbSet<BranchSnapshot> BranchSnapshots => inner.BranchSnapshots;
        public DatabaseFacade Database => inner.Database;
        public DbTransaction? CurrentDbTransaction => inner.CurrentDbTransaction;
        public Task<T> ExecuteWithCompanyBranchScopeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) => action();
        public Task ExecuteWithCompanyBranchScopeAsync(Func<Task> action, CancellationToken cancellationToken = default) => action();
        public Task LockAccountsAsync(Guid[] accountIds, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<string> NextReceiptNumberAsync(string prefix, int year, CancellationToken cancellationToken) => Task.FromResult($"{prefix}-{year}-000001");
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
    }
}
