using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Features.Accounts.Commands.DeleteAccount;
using Finance.Application.Features.Accounts.Queries.GetAccountById;
using Finance.Application.Features.Accounts.Queries.ListAccounts;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;

namespace AydoganERP.Tests;

public class DeleteFinancialAccountTests
{
    [Fact]
    public async Task DeleteAccount_UnusedAccount_RemovesFromDatabase()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var account = FinancialAccount.Create("Yedek Kasa", FinancialAccountType.Cash, "TRY");
        account.BranchId = branchId;
        db.FinancialAccounts.Add(account);
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var deleted = await handler.Handle(new DeleteAccountCommand(account.Id), CancellationToken.None);

        Assert.True(deleted);
        Assert.False(await db.FinancialAccounts.AnyAsync(a => a.Id == account.Id));
    }

    [Fact]
    public async Task DeleteAccount_MissingAccount_ThrowsNotFoundException()
    {
        var (db, tenant, _) = CreateDbContext();
        await using var _ = db;

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new DeleteAccountCommand(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAccount_WithAccountMovement_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var account = CreateAccount(branchId, "Kasa 1");
        db.FinancialAccounts.Add(account);
        db.AccountMovements.Add(AccountMovement.Create(
            account.Id,
            Guid.NewGuid(),
            DateTime.UtcNow,
            AccountMovementDirection.In,
            MoneyAmount.Create(100m, "TRY", 1m),
            100m));
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(account.Id), CancellationToken.None));
        Assert.Equal("Bu hesapta kayıtlı hareket bulunduğu için silinemez. Hesabı pasife alabilirsiniz.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WithFinancialTransactionAsCounterAccount_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var source = CreateAccount(branchId, "Kaynak Kasa");
        var target = CreateAccount(branchId, "Hedef Kasa");
        db.FinancialAccounts.AddRange(source, target);
        db.FinancialTransactions.Add(FinancialTransaction.CreateTransfer(
            source.Id,
            target.Id,
            DateTime.UtcNow,
            MoneyAmount.Create(250m, "TRY", 1m),
            MoneyAmount.Create(250m, "TRY", 1m)));
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(target.Id), CancellationToken.None));
        Assert.Equal("Bu hesapta kayıtlı hareket bulunduğu için silinemez. Hesabı pasife alabilirsiniz.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WithCommercialReceiptPayment_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var account = CreateAccount(branchId, "Fiş Kasası");
        db.FinancialAccounts.Add(account);
        db.CommercialReceiptPayments.Add(CommercialReceiptPayment.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            account.Id,
            PaymentChannel.Cash,
            MoneyAmount.Create(50m, "TRY", 1m),
            DateTime.UtcNow));
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(account.Id), CancellationToken.None));
        Assert.Equal("Bu hesapta kayıtlı hareket bulunduğu için silinemez. Hesabı pasife alabilirsiniz.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WithCheckNoteBankAccount_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var bank = CreateAccount(branchId, "Banka 1", FinancialAccountType.Bank);
        var (note, history) = CheckNote.CreateReceived(
            CheckNoteKind.Check,
            "CHK-001",
            Guid.NewGuid(),
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc),
            MoneyAmount.Create(1000m, "TRY", 1m));
        var depositHistory = note.DepositToBank(bank.Id, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc));

        db.FinancialAccounts.Add(bank);
        db.CheckNotes.Add(note);
        db.CheckNoteHistories.AddRange(history, depositHistory);
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(bank.Id), CancellationToken.None));
        Assert.Equal("Bu hesaba bağlı çek veya senet kaydı bulunduğu için silinemez.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WithCheckNoteHistoryOnly_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var bank = CreateAccount(branchId, "Banka History", FinancialAccountType.Bank);
        var history = CheckNoteHistory.Create(
            Guid.NewGuid(),
            CheckNoteStatus.InPortfolio,
            CheckNoteStatus.DepositedToBank,
            new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc),
            accountId: bank.Id);

        db.FinancialAccounts.Add(bank);
        db.CheckNoteHistories.Add(history);
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(bank.Id), CancellationToken.None));
        Assert.Equal("Bu hesaba bağlı çek veya senet kaydı bulunduğu için silinemez.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WithChildSettlementAccount_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var bank = CreateAccount(branchId, "Ana Banka", FinancialAccountType.Bank);
        var pos = FinancialAccount.Create("POS 1", FinancialAccountType.Pos, "TRY", settlementAccountId: bank.Id);
        pos.BranchId = branchId;

        db.FinancialAccounts.AddRange(bank, pos);
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(bank.Id), CancellationToken.None));
        Assert.Equal("Bu hesaba bağlı POS veya takas hesabı bulunduğu için silinemez.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WhenIsDefaultFlagSet_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var account = CreateAccount(branchId, "Varsayılan Kasa");
        account.SetDefault(true);
        db.FinancialAccounts.Add(account);
        await db.SaveChangesAsync();

        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, new StubBranchDirectory());
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(account.Id), CancellationToken.None));
        Assert.Equal("Bu hesap varsayılan şube hesabı olarak tanımlı olduğu için silinemez. Önce varsayılan bağlantıyı kaldırın.", ex.Message);
    }

    [Fact]
    public async Task DeleteAccount_WhenReferencedAsBranchDefaultCashAccount_ThrowsTurkishDomainException()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var account = CreateAccount(branchId, "Şube Nakit Kasası");
        db.FinancialAccounts.Add(account);
        await db.SaveChangesAsync();

        var branches = new StubBranchDirectory([account.Id]);
        var handler = new DeleteAccountCommandHandler(db, new TestCurrentUser(), tenant, branches);
        var ex = await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new DeleteAccountCommand(account.Id), CancellationToken.None));
        Assert.Equal("Bu hesap varsayılan şube hesabı olarak tanımlı olduğu için silinemez. Önce varsayılan bağlantıyı kaldırın.", ex.Message);
    }

    [Fact]
    public async Task ListAndGetAccountQueries_PopulateHasMovementsAndCanDeleteAccurately()
    {
        var (db, tenant, branchId) = CreateDbContext();
        await using var _ = db;

        var freeAccount = CreateAccount(branchId, "Serbest Kasa");
        var movedAccount = CreateAccount(branchId, "Hareketli Kasa");
        var branchDefaultAccount = CreateAccount(branchId, "Varsayılan Şube Kasası");
        var settlementParent = CreateAccount(branchId, "Takas Bankası", FinancialAccountType.Bank);
        var posAccount = FinancialAccount.Create("Bağlı POS", FinancialAccountType.Pos, "TRY", settlementAccountId: settlementParent.Id);
        posAccount.BranchId = branchId;

        db.FinancialAccounts.AddRange(freeAccount, movedAccount, branchDefaultAccount, settlementParent, posAccount);
        db.AccountMovements.Add(AccountMovement.Create(
            movedAccount.Id,
            Guid.NewGuid(),
            DateTime.UtcNow,
            AccountMovementDirection.In,
            MoneyAmount.Create(10m, "TRY", 1m),
            10m));
        await db.SaveChangesAsync();

        var branches = new StubBranchDirectory([branchDefaultAccount.Id]);

        var listHandler = new ListAccountsQueryHandler(db, bankAccountReader: null, branches, tenant);
        var list = await listHandler.Handle(new ListAccountsQuery(), CancellationToken.None);

        var freeDto = Assert.Single(list, d => d.Id == freeAccount.Id);
        Assert.False(freeDto.HasMovements);
        Assert.True(freeDto.CanDelete);

        var movedDto = Assert.Single(list, d => d.Id == movedAccount.Id);
        Assert.True(movedDto.HasMovements);
        Assert.False(movedDto.CanDelete);

        var defaultDto = Assert.Single(list, d => d.Id == branchDefaultAccount.Id);
        Assert.False(defaultDto.HasMovements);
        Assert.False(defaultDto.CanDelete);

        var parentDto = Assert.Single(list, d => d.Id == settlementParent.Id);
        Assert.False(parentDto.HasMovements);
        Assert.False(parentDto.CanDelete);

        var posDto = Assert.Single(list, d => d.Id == posAccount.Id);
        Assert.False(posDto.HasMovements);
        Assert.True(posDto.CanDelete);

        var getHandler = new GetAccountByIdQueryHandler(db, bankAccountReader: null, branches, tenant);

        var getFree = await getHandler.Handle(new GetAccountByIdQuery(freeAccount.Id), CancellationToken.None);
        Assert.False(getFree.HasMovements);
        Assert.True(getFree.CanDelete);

        var getMoved = await getHandler.Handle(new GetAccountByIdQuery(movedAccount.Id), CancellationToken.None);
        Assert.True(getMoved.HasMovements);
        Assert.False(getMoved.CanDelete);

        var getDefault = await getHandler.Handle(new GetAccountByIdQuery(branchDefaultAccount.Id), CancellationToken.None);
        Assert.False(getDefault.HasMovements);
        Assert.False(getDefault.CanDelete);
    }

    private static FinancialAccount CreateAccount(
        Guid branchId,
        string name,
        FinancialAccountType accountType = FinancialAccountType.Cash)
    {
        var account = FinancialAccount.Create(name, accountType, "TRY");
        account.BranchId = branchId;
        return account;
    }

    private static (FinanceDbContext Db, FixedTenantContext Tenant, Guid BranchId) CreateDbContext()
    {
        var branchId = Guid.NewGuid();
        var tenant = new FixedTenantContext(Guid.NewGuid(), Guid.NewGuid(), branchId);
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return (new FinanceDbContext(options, tenant), tenant, branchId);
    }

    private sealed class FixedTenantContext(Guid tenantId, Guid companyId, Guid branchId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? CompanyId { get; } = companyId;
        public Guid? BranchId { get; private set; } = branchId;
        public bool IsAllBranchesScope { get; private set; }

        public void SetTenant(Guid id) { }
        public void SetCompany(Guid id) { }
        public void SetBranch(Guid id) { BranchId = id; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class TestCurrentUser : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@local";
        public Guid? UserId => Guid.NewGuid();
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => false;
    }

    private sealed class StubBranchDirectory(IEnumerable<Guid>? defaultCashAccountIds = null) : IBranchDirectory
    {
        private readonly HashSet<Guid> _defaultCashAccountIds = defaultCashAccountIds?.ToHashSet() ?? [];

        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>([]);

        public Task<IReadOnlyList<BranchInfo>> GetActiveBranchesForTenantAsync(Guid tenantId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<BranchInfo>>([]);

        public Task<IReadOnlyDictionary<Guid, BranchInfo>> GetByIdsAsync(Guid tenantId, Guid companyId, IReadOnlyCollection<Guid> branchIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<Guid, BranchInfo>>(new Dictionary<Guid, BranchInfo>());

        public Task<BranchInfo?> GetDefaultBranchAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<BranchInfo?>(null);

        public Task<IReadOnlySet<Guid>> GetDefaultCashAccountIdsAsync(Guid tenantId, Guid companyId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlySet<Guid>>(_defaultCashAccountIds);
    }
}
