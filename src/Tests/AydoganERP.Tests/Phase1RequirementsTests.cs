using System.Data.Common;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using CompanySettings.Contracts;
using Finance.Application.Abstractions;
using Finance.Application.Features.Accounts.Queries.GetAccountById;
using Finance.Application.Features.Accounts.Queries.ListAccounts;
using Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;
using Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CustomerLedger.Commands.CreateOpeningBalance;
using Finance.Application.Features.Invoices.Commands.CreateInvoice;
using Finance.Application.Features.Invoices.Commands.IssueInvoice;
using Finance.Application.Features.Invoices.Commands.UpdateInvoice;
using Finance.Application.Features.Invoices.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Finance.Infrastructure.Data;
using Identity.Application.Abstractions;
using Identity.Application.Common;
using Identity.Application.Features.Invitations.Commands.ApproveInvitation;
using Identity.Domain.Entities;
using Identity.Domain.Interfaces;
using Identity.Infrastructure.Data;
using Inventory.Application.Abstractions;
using Inventory.Application.Features.Products.Queries.ListProducts;
using Inventory.Application.Features.StockMovements.Queries.ListStockMovements;
using Inventory.Application.Features.StockVouchers.Commands.CreateStockVoucher;
using Inventory.Application.Features.StockVouchers.Common;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SystemReference.Contracts;
using TenantManagement.Contracts;

namespace AydoganERP.Tests;

public class Phase1RequirementsTests
{
    [Fact]
    public async Task ListProductsQueryHandler_AppliesFiltersAndSorting()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateInventoryDb(tenant);

        var p1 = new Product(Guid.NewGuid(), "SKU-002", new ProductData("Kalem", "C62", SalesPrice: 20m, PurchasePrice: 10m, Brand: "Faber", ProductType: ProductType.Goods, TrackLot: true), stockQuantity: 5m);
        var p2 = new Product(Guid.NewGuid(), "SKU-001", new ProductData("Defter", "BX", SalesPrice: 50m, PurchasePrice: 25m, Brand: "Moleskine", ProductType: ProductType.Goods, TrackLot: false), stockQuantity: 0m);
        var p3 = new Product(Guid.NewGuid(), "SKU-003", new ProductData("Danışmanlık", "C62", SalesPrice: 100m, PurchasePrice: 0m, Brand: "Faber", ProductType: ProductType.Service, TrackLot: false), stockQuantity: 0m);

        db.Products.AddRange(p1, p2, p3);
        await db.SaveChangesAsync();

        var handler = new ListProductsQueryHandler(db);

        var filtered = await handler.Handle(
            new ListProductsQuery(ProductType: ProductType.Goods, Brand: "faber", UnitCode: "c62", StockState: "instock", TrackLot: true),
            CancellationToken.None);
        Assert.Single(filtered.Items);
        Assert.Equal("SKU-002", filtered.Items[0].Sku);

        var outOfStock = await handler.Handle(new ListProductsQuery(StockState: "outstock", SortBy: "salesPrice", SortDesc: true), CancellationToken.None);
        Assert.Equal(["SKU-003", "SKU-001"], outOfStock.Items.Select(i => i.Sku).ToArray());

        var validator = new ListProductsQueryValidator();
        Assert.False(validator.Validate(new ListProductsQuery(StockState: "unknown")).IsValid);
        Assert.False(validator.Validate(new ListProductsQuery(SortBy: "hackField")).IsValid);
    }

    [Fact]
    public async Task ListStockMovementsQueryHandler_EnrichesWarehouseAndLocationNames_AndFiltersByLocation()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateInventoryDb(tenant);

        var w1 = Warehouse.Create(Guid.NewGuid(), "DEP1", new WarehouseData("Merkez Depo", WarehouseType.Standard), isDefault: true);
        var w2 = Warehouse.Create(Guid.NewGuid(), "DEP2", new WarehouseData("Şube Depo", WarehouseType.Store));
        w2.BranchId = Guid.NewGuid(); // cross-branch counter warehouse
        var loc = WarehouseLocation.Create(Guid.NewGuid(), w1.Id, "A-01", "Raf A1", LocationType.Standard);
        var product = new Product(Guid.NewGuid(), "PRD-1", new ProductData("Ürün 1"), 10m);

        var m1 = new StockMovement(Guid.NewGuid(), product.Id, -5m, StockMovementType.Transfer, "TRF-1", null, warehouseId: w1.Id, counterWarehouseId: w2.Id, locationId: loc.Id)
        {
            BranchId = tenant.BranchId!.Value
        };
        var m2 = new StockMovement(Guid.NewGuid(), product.Id, 2m, StockMovementType.Purchase, "AF-1", null, warehouseId: w1.Id, locationId: null)
        {
            BranchId = tenant.BranchId!.Value
        };

        db.Warehouses.Add(w1);
        await db.SaveChangesAsync();

        var previousBranch = tenant.BranchId!.Value;
        tenant.SetBranch(w2.BranchId);
        db.Warehouses.Add(w2);
        await db.SaveChangesAsync();

        tenant.SetBranch(previousBranch);
        db.WarehouseLocations.Add(loc);
        db.Products.Add(product);
        db.StockMovements.AddRange(m1, m2);
        await db.SaveChangesAsync();

        var handler = new ListStockMovementsQueryHandler(db);
        var all = await handler.Handle(new ListStockMovementsQuery(), CancellationToken.None);
        Assert.Equal(2, all.Count);

        var transfer = all.Single(x => x.Id == m1.Id);
        Assert.Equal("DEP1", transfer.WarehouseCode);
        Assert.Equal("Merkez Depo", transfer.WarehouseName);
        Assert.Equal("DEP2", transfer.CounterWarehouseCode);
        Assert.Equal("Şube Depo", transfer.CounterWarehouseName);
        Assert.Equal("A-01", transfer.LocationCode);
        Assert.Equal("Raf A1", transfer.LocationName);

        var byLocation = await handler.Handle(new ListStockMovementsQuery(LocationId: loc.Id), CancellationToken.None);
        Assert.Single(byLocation);
        Assert.Equal(m1.Id, byLocation[0].Id);
    }

    [Fact]
    public async Task ListAndGetAccounts_EnrichCompanyBankIbanAndBranch_AndSupportCheckAccountTypes()
    {
        var tenant = new FixedTenantContext();
        await using var db = CreateFinanceDb(tenant);
        var bankAccountId = Guid.NewGuid();

        var collectionAcc = FinancialAccount.Create("Tahsil Çek Hesabı", FinancialAccountType.CheckCollection, "TRY", 0m, companyBankAccountId: bankAccountId);
        var collateralAcc = FinancialAccount.Create("Teminat Çek Hesabı", FinancialAccountType.CheckCollateral, "TRY", 0m);
        db.FinancialAccounts.AddRange(collectionAcc, collateralAcc);
        await db.SaveChangesAsync();

        var reader = new StubCompanyBankAccountReader(new Dictionary<Guid, CompanyBankAccountSummary>
        {
            [bankAccountId] = new(bankAccountId, "Akbank", "Kadıköy Şubesi", "TR120004600000000000000001", "TRY", true)
        });

        var listHandler = new ListAccountsQueryHandler(db, reader);
        var list = await listHandler.Handle(new ListAccountsQuery(), CancellationToken.None);
        Assert.Equal(2, list.Count);
        Assert.Equal(1, reader.CallCount);

        var enriched = list.Single(x => x.Id == collectionAcc.Id);
        Assert.Equal("TR120004600000000000000001", enriched.CompanyBankAccountIban);
        Assert.Equal("Kadıköy Şubesi", enriched.CompanyBankAccountBranchName);
        Assert.Equal(FinancialAccountType.CheckCollection, enriched.AccountType);

        var plain = list.Single(x => x.Id == collateralAcc.Id);
        Assert.Null(plain.CompanyBankAccountIban);
        Assert.Equal(FinancialAccountType.CheckCollateral, plain.AccountType);

        var getHandler = new GetAccountByIdQueryHandler(db, reader);
        var detail = await getHandler.Handle(new GetAccountByIdQuery(collectionAcc.Id), CancellationToken.None);
        Assert.Equal("TR120004600000000000000001", detail.CompanyBankAccountIban);
    }

    [Fact]
    public async Task CheckNotes_FiltersByBankCodeAndAccount_AndBatchCreatesAtomicallyWithLedger()
    {
        var tenant = new FixedTenantContext();
        await using var rawDb = CreateFinanceDb(tenant);
        var db = new TestFinanceDbContext(rawDb);
        var user = new TestCurrentUser();
        var branches = new StubBranchDirectory(tenant.BranchId!.Value);
        var customerId = Guid.NewGuid();
        var bankAccountId = Guid.NewGuid();
        var issueDate = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

        var batchHandler = new CreateCheckNotesBatchCommandHandler(db, tenant, user, branches);
        var batchResult = await batchHandler.Handle(
            new CreateCheckNotesBatchCommand(
                CheckNoteKind.Check,
                CheckNoteDirection.Received,
                customerId,
                issueDate,
                [
                    new CreateCheckNotesBatchItem("CHK-101", issueDate.AddDays(30), 1000m, "P-1"),
                    new CreateCheckNotesBatchItem("CHK-102", issueDate.AddDays(60), 2000m, "P-2")
                ],
                BankCode: "0046",
                BankName: "Akbank"),
            CancellationToken.None);

        Assert.Equal(2, batchResult.Count);
        var balance = await rawDb.CustomerBalances.SingleAsync(b => b.CustomerId == customerId);
        Assert.Equal(3000m, balance.CreditTotal);
        Assert.Equal(-3000m, balance.Balance);

        var firstNote = await rawDb.CheckNotes.FirstAsync(n => n.DocumentNumber == "CHK-101");
        var history = firstNote.DepositToBank(bankAccountId, issueDate.AddDays(1));
        rawDb.CheckNoteHistories.Add(history);
        var (otherBankNote, otherHistory) = CheckNote.CreateReceived(
            CheckNoteKind.Check, "CHK-201", customerId, issueDate, issueDate.AddDays(45),
            MoneyAmount.Create(500m, "TRY", 1m), bankCode: "0010", bankName: "Ziraat");
        rawDb.CheckNotes.Add(otherBankNote);
        rawDb.CheckNoteHistories.Add(otherHistory);
        await rawDb.SaveChangesAsync();

        var listHandler = new ListCheckNotesQueryHandler(rawDb);
        var byBank = await listHandler.Handle(new ListCheckNotesQuery(BankCode: "0046"), CancellationToken.None);
        Assert.Equal(2, byBank.TotalCount);

        var byAccount = await listHandler.Handle(new ListCheckNotesQuery(BankAccountId: bankAccountId), CancellationToken.None);
        Assert.Single(byAccount.Items);
        Assert.Equal("CHK-101", byAccount.Items[0].DocumentNumber);

        var validator = new CreateCheckNotesBatchCommandValidator();
        Assert.False(validator.Validate(new CreateCheckNotesBatchCommand(
            CheckNoteKind.Check, CheckNoteDirection.Received, customerId, issueDate,
            [new CreateCheckNotesBatchItem("ONLY-ONE", issueDate.AddDays(10), 100m)])).IsValid);
        Assert.False(validator.Validate(new CreateCheckNotesBatchCommand(
            CheckNoteKind.Check, CheckNoteDirection.Received, customerId, issueDate,
            [
                new CreateCheckNotesBatchItem("DUP-1", issueDate.AddDays(10), 100m),
                new CreateCheckNotesBatchItem("dup-1", issueDate.AddDays(20), 200m)
            ])).IsValid);
    }

    [Fact]
    public async Task InvoicesAndReceipts_AllowManualDocumentNumbers_AndEnforceUniqueness()
    {
        var tenant = new FixedTenantContext();
        await using var rawDb = CreateFinanceDb(tenant);
        var db = new TestFinanceDbContext(rawDb);
        var user = new TestCurrentUser();
        var branches = new StubBranchDirectory(tenant.BranchId!.Value);
        var taxCodes = new StubTaxCodeDirectory();

        var createHandler = new CreateInvoiceCommandHandler(db, [], taxCodes, [], tenant, user, branches);
        var created = await createHandler.Handle(
            new CreateInvoiceCommand(
                InvoiceType.Outgoing,
                new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc),
                DocumentType: EDocumentType.None,
                DocumentNumber: "  ELDEN-2026-001  ",
                Lines: [new InvoiceLineItem(null, "Mal", 1, 100m, 20m)]),
            CancellationToken.None);

        Assert.Equal("ELDEN-2026-001", created.DocumentNumber);

        var updateHandler = new UpdateInvoiceCommandHandler(db, [], taxCodes, []);
        var updated = await updateHandler.Handle(
            new UpdateInvoiceCommand(
                created.Id,
                new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc),
                DocumentType: EDocumentType.None,
                DocumentNumber: "ELDEN-2026-002",
                Lines: [new InvoiceLineItem(null, "Mal", 1, 100m, 20m)]),
            CancellationToken.None);
        Assert.Equal("ELDEN-2026-002", updated.DocumentNumber);

        var issueHandler = new IssueInvoiceCommandHandler(db, new ThrowingDocumentNumberAllocator());
        var issued = await issueHandler.Handle(new IssueInvoiceCommand(created.Id), CancellationToken.None);
        Assert.Equal(InvoiceStatus.Issued, issued.Status);
        Assert.Equal("ELDEN-2026-002", issued.DocumentNumber);
        Assert.Null(issued.Ettn);

        // Duplicate outgoing document number rejected.
        await Assert.ThrowsAsync<DomainException>(() => createHandler.Handle(
            new CreateInvoiceCommand(
                InvoiceType.Outgoing,
                new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc),
                DocumentType: EDocumentType.None,
                DocumentNumber: "ELDEN-2026-002",
                Lines: [new InvoiceLineItem(null, "Mal", 1, 100m, 20m)]),
            CancellationToken.None));

        // Commercial receipt manual receipt number preserved on post.
        var receipt = CommercialReceipt.Create(
            CommercialReceiptType.Purchase,
            new CommercialReceiptHeader(
                new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc),
                CustomerId: Guid.NewGuid(),
                CustomerName: "Tedarikçi A.Ş.",
                ReceiptNumber: "MAN-FIS-001"));
        receipt.BranchId = tenant.BranchId!.Value;
        receipt.ReplaceLines([new CommercialReceiptLineData(null, "Ürün", 1m, 50m, 20m)]);
        rawDb.CommercialReceipts.Add(receipt);
        await rawDb.SaveChangesAsync();

        await CommercialReceiptPoster.PostAsync(db, receipt, null, DateTime.UtcNow, CancellationToken.None);
        await rawDb.SaveChangesAsync();
        Assert.Equal("MAN-FIS-001", receipt.ReceiptNumber);
        Assert.Equal(CommercialReceiptStatus.Posted, receipt.Status);
    }

    [Fact]
    public async Task ApproveInvitationCommandHandler_HandlesNewAndExistingUsersWithoutToken()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var tenant = new FixedTenantContext(tenantId, companyId, Guid.NewGuid());
        var options = new DbContextOptionsBuilder<IdentityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var rawDb = new IdentityDbContext(options);
        var db = new TestIdentityDbContext(rawDb);
        var role = new Role(Guid.NewGuid(), "Member", tenantId);
        rawDb.Roles.Add(role);

        var (newInv, _) = Invitation.Create(tenantId, "new@example.com", Guid.NewGuid(), [new InvitationAssignment(role.Id, companyId)]);
        var (existingInv, _) = Invitation.Create(tenantId, "existing@example.com", Guid.NewGuid(), [new InvitationAssignment(role.Id, companyId)]);
        var existingUser = new User(Guid.NewGuid(), "existing@example.com", "hashed:oldpass");
        rawDb.Invitations.AddRange(newInv, existingInv);
        rawDb.Users.Add(existingUser);
        await rawDb.SaveChangesAsync();

        var user = new TestCurrentUser(tenantPermissions: new HashSet<string> { "user.invite" });
        var directory = new StubTenantDirectory(tenantId, companyId, userLimit: 10);
        var branches = new StubBranchDirectory(tenant.BranchId!.Value);
        var guard = new AccessGuard(db, tenant, user, directory, branches);
        var handler = new ApproveInvitationCommandHandler(db, guard, new StubPasswordHasher(), directory, branches);

        // New user without password -> ValidationException.
        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new ApproveInvitationCommand(newInv.Id, null), CancellationToken.None));

        // New user with password -> created & activated.
        var created = await handler.Handle(new ApproveInvitationCommand(newInv.Id, "StrongPass123!"), CancellationToken.None);
        Assert.Equal(tenantId, created.TenantId);
        Assert.NotNull((await rawDb.Invitations.FindAsync(newInv.Id))!.AcceptedAt);

        // Existing user without password -> membership activated without changing password.
        var acceptedExisting = await handler.Handle(new ApproveInvitationCommand(existingInv.Id, null), CancellationToken.None);
        Assert.Equal(existingUser.Id, acceptedExisting.UserId);
        Assert.Equal("hashed:oldpass", (await rawDb.Users.FindAsync(existingUser.Id))!.PasswordHash);
    }

    [Fact]
    public async Task AllBranchesScope_OpeningBalanceDefaultsToMainBranch_AndStockVoucherUsesWarehouseBranch()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var defaultBranchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();

        var tenant = new FixedTenantContext(tenantId, companyId, branchId: null);
        tenant.SetAllBranchesScope();
        var user = new TestCurrentUser(canAccessAllBranches: true);
        var branches = new StubBranchDirectory(defaultBranchId, otherBranchId);

        // Opening balance under allBranches=true without explicit BranchId -> uses default branch.
        await using var finRawDb = CreateFinanceDb(tenant);
        var finDb = new TestFinanceDbContext(finRawDb);
        var openingHandler = new CreateOpeningBalanceCommandHandler(finDb, tenant, user, branches);
        var customerId = Guid.NewGuid();
        await openingHandler.Handle(
            new CreateOpeningBalanceCommand(customerId, new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc), LedgerDirection.Debit, 750m),
            CancellationToken.None);
        var entry = await finRawDb.CustomerLedgerEntries.SingleAsync(e => e.CustomerId == customerId);
        Assert.Equal(defaultBranchId, entry.BranchId);

        // Stock voucher under allBranches=true -> derives BranchId from selected warehouse.
        await using var invDb = CreateInventoryDb(tenant);
        var warehouse = Warehouse.Create(Guid.NewGuid(), "WH-SUBE", new WarehouseData("Şube Depo", WarehouseType.Store));
        warehouse.BranchId = otherBranchId;
        var product = new Product(Guid.NewGuid(), "STK-100", new ProductData("Ürün 100"), 10m);
        invDb.Warehouses.Add(warehouse);
        invDb.Products.Add(product);
        await invDb.SaveChangesAsync();

        var voucherHandler = new CreateStockVoucherCommandHandler(invDb, user);
        var voucher = await voucherHandler.Handle(
            new CreateStockVoucherCommand(
                StockVoucherType.Receipt,
                warehouse.Id,
                new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc),
                [new StockVoucherLineInput(product.Id, 5m)],
                VoucherNumber: "GMY-ALL-001"),
            CancellationToken.None);
        Assert.Equal(otherBranchId, voucher.BranchId);
    }

    private static InventoryDbContext CreateInventoryDb(ITenantContext tenant) =>
        new(new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, tenant);

    private static FinanceDbContext CreateFinanceDb(ITenantContext tenant) =>
        new(new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options, tenant);

    private sealed class FixedTenantContext : ITenantContext
    {
        public Guid? TenantId { get; }
        public Guid? CompanyId { get; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; }

        public FixedTenantContext(Guid? tenantId = null, Guid? companyId = null, Guid? branchId = null)
        {
            TenantId = tenantId ?? Guid.NewGuid();
            CompanyId = companyId ?? Guid.NewGuid();
            BranchId = branchId ?? Guid.NewGuid();
        }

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

    private sealed class TestCurrentUser(bool canAccessAllBranches = true, IReadOnlySet<string>? tenantPermissions = null) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "admin@test.local";
        public Guid? UserId => Guid.NewGuid();
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions => new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions => tenantPermissions ?? new HashSet<string>();
        public bool CanAccessAllBranches => canAccessAllBranches;
    }

    private sealed class StubCompanyBankAccountReader(IReadOnlyDictionary<Guid, CompanyBankAccountSummary> map) : ICompanyBankAccountReader
    {
        public int CallCount { get; private set; }
        public Task<IReadOnlyDictionary<Guid, CompanyBankAccountSummary>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult<IReadOnlyDictionary<Guid, CompanyBankAccountSummary>>(
                ids.Where(map.ContainsKey).Distinct().ToDictionary(id => id, id => map[id]));
        }
    }

    private sealed class StubBranchDirectory(Guid defaultBranchId, Guid? secondBranchId = null) : IBranchDirectory
    {
        private readonly BranchInfo _default = new(defaultBranchId, Guid.Empty, "001", "Merkez", true, true);
        private readonly BranchInfo? _second = secondBranchId.HasValue
            ? new(secondBranchId.Value, Guid.Empty, "002", "Şube", false, true)
            : null;

        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>(_second is null ? [_default] : [_default, _second]);

        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>(_second is null ? [_default] : [_default, _second]);

        public Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(Guid tenantId, Guid companyId, IReadOnlyCollection<Guid> branchIds, CancellationToken ct = default)
        {
            var list = _second is null ? new[] { _default } : [_default, _second];
            return Task.FromResult<IReadOnlyDictionary<Guid, BranchInfo>>(list.Where(b => branchIds.Contains(b.Id)).ToDictionary(b => b.Id));
        }

        public Task<BranchInfo?> GetDefaultBranchAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<BranchInfo?>(_default);
    }

    private sealed class StubTenantDirectory(Guid tenantId, Guid companyId, int? userLimit) : ITenantDirectory
    {
        public Task<bool> IsTenantActiveAsync(Guid tId, CancellationToken ct = default) => Task.FromResult(tId == tenantId);
        public Task<TenantLicenseAccess?> GetLicenseAccessAsync(Guid tId, CancellationToken ct = default) => Task.FromResult<TenantLicenseAccess?>(null);
        public Task<int?> GetUserLimitAsync(Guid tId, CancellationToken ct = default) => Task.FromResult(userLimit);
        public Task<int?> GetCompanyLimitAsync(Guid tId, CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetStorageQuotaMbAsync(Guid tId, CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetMonthlyEInvoiceLimitAsync(Guid tId, CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<IReadOnlyList<string>> GetEnabledFeaturesAsync(Guid tId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);
        public Task<IReadOnlyList<CompanyInfo>> GetActiveCompaniesAsync(Guid tId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CompanyInfo>>([new CompanyInfo(companyId, "Test A.Ş.", true)]);
        public Task<CompanyProfile?> GetCompanyProfileAsync(Guid tId, Guid cId, CancellationToken ct = default) =>
            Task.FromResult<CompanyProfile?>(null);
    }

    private sealed class StubTaxCodeDirectory : ITaxCodeDirectory
    {
        public Task<string?> FindProblemAsync(IEnumerable<string?> exemptionCodes, IEnumerable<string?> withholdingCodes, CancellationToken ct = default) =>
            Task.FromResult<string?>(null);
    }

    private sealed class ThrowingDocumentNumberAllocator : IDocumentNumberAllocator
    {
        public Task<string> AllocateAsync(CompanySettings.Contracts.Enums.DocumentType documentType, int year, DbTransaction transaction, Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not allocate series number for manual document.");

        public Task<bool> SetNextNumberAsync(Guid seriesId, int year, long nextNumber, DbTransaction transaction, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not set series number for manual document.");

        public Task<string?> PeekAsync(CompanySettings.Contracts.Enums.DocumentType documentType, int year, DbTransaction transaction, Guid? seriesId = null, Guid? branchId = null, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Should not peek series number for manual document.");
    }

    private sealed class StubPasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password) => $"hashed:{password}";
        public bool VerifyPassword(string password, string passwordHash) => passwordHash == $"hashed:{password}";
    }

    private sealed class TestIdentityDbContext(IdentityDbContext inner) : IIdentityDbContext
    {
        public DbSet<Tenant> Tenants => inner.Tenants;
        public DbSet<User> Users => inner.Users;
        public DbSet<TenantUser> TenantUsers => inner.TenantUsers;
        public DbSet<Role> Roles => inner.Roles;
        public DbSet<Permission> Permissions => inner.Permissions;
        public DbSet<RolePermission> RolePermissions => inner.RolePermissions;
        public DbSet<UserRole> UserRoles => inner.UserRoles;
        public DbSet<Invitation> Invitations => inner.Invitations;
        public DbSet<UserPreference> UserPreferences => inner.UserPreferences;
        public DbSet<RefreshToken> RefreshTokens => inner.RefreshTokens;
        public DbSet<UserLoginHistory> UserLoginHistories => inner.UserLoginHistories;
        public DatabaseFacade Database => inner.Database;
        public DbTransaction? CurrentDbTransaction => null;
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task RunExclusiveAsync(Guid tenantId, Func<Task> work, CancellationToken cancellationToken) => work();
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
        public DbSet<Finance.Domain.Entities.BranchSnapshot> BranchSnapshots => inner.BranchSnapshots;
        public DatabaseFacade Database => inner.Database;
        public Task<T> ExecuteWithCompanyBranchScopeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) => action();
        public Task ExecuteWithCompanyBranchScopeAsync(Func<Task> action, CancellationToken cancellationToken = default) => action();
        public DbTransaction? CurrentDbTransaction => inner.CurrentDbTransaction;
        public Task LockAccountsAsync(Guid[] accountIds, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task LockCustomerBalanceAsync(Guid customerId, string currency, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<string> NextReceiptNumberAsync(string prefix, int year, CancellationToken cancellationToken) =>
            Task.FromResult($"{prefix}-{year}-000001");
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
    }
}
