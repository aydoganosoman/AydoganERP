using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;
using Finance.Application.Features.Transactions.Queries.ListTransactions;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AydoganERP.Tests;

public class FinancePagedQueryHandlerTests
{
    [Fact]
    public async Task ListTransactionsQueryHandler_ReturnsPagePageSizeAndTotalCountInCorrectOrder()
    {
        await using var db = CreateDbContext();
        var accountId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var baseDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 5; i++)
        {
            db.FinancialTransactions.Add(
                FinancialTransaction.CreateCollection(
                    accountId,
                    customerId,
                    baseDate.AddDays(i),
                    PaymentChannel.Cash,
                    MoneyAmount.Create(100m + i, "TRY", 1m),
                    documentNumber: $"TAH-{i + 1}"
                )
            );
        }

        await db.SaveChangesAsync();

        var handler = new ListTransactionsQueryHandler(db);
        var result = await handler.Handle(new ListTransactionsQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task ListCheckNotesQueryHandler_ReturnsPagePageSizeAndTotalCountInCorrectOrder()
    {
        await using var db = CreateDbContext();
        var customerId = Guid.NewGuid();
        var issueDate = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 5; i++)
        {
            var (note, history) = CheckNote.CreateReceived(
                CheckNoteKind.Check,
                $"CHK-{i + 1}",
                customerId,
                issueDate,
                issueDate.AddDays(30 + i),
                MoneyAmount.Create(500m + i, "TRY", 1m)
            );
            db.CheckNotes.Add(note);
            db.CheckNoteHistories.Add(history);
        }

        await db.SaveChangesAsync();

        var handler = new ListCheckNotesQueryHandler(db);
        var result = await handler.Handle(new ListCheckNotesQuery(Page: 2, PageSize: 2), CancellationToken.None);

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    private static FinanceDbContext CreateDbContext()
    {
        var tenant = new FixedTenantContext(Guid.NewGuid(), Guid.NewGuid());
        var options = new DbContextOptionsBuilder<FinanceDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new FinanceDbContext(options, tenant);
    }

    private sealed class FixedTenantContext(Guid tenantId, Guid companyId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? CompanyId { get; } = companyId;
        public Guid? BranchId { get; private set; } = Guid.NewGuid();
        public bool IsAllBranchesScope { get; private set; }

        public void SetTenant(Guid id) { }

        public void SetCompany(Guid id) { }

        public void SetBranch(Guid id) { BranchId = id; IsAllBranchesScope = false; }

        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }
}
