using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Features.Invoices.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Inventory.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Finance.Domain.Enums;
using Inventory.Domain.Enums;

namespace AydoganERP.Tests;

public class ReturnInvoiceTests
{
    private sealed class StubTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; } = Guid.NewGuid();
        public Guid? CompanyId { get; private set; } = Guid.NewGuid();
        public Guid? BranchId { get; private set; } = Guid.NewGuid();
        public bool IsAllBranchesScope { get; private set; }
        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    [Fact]
    public void StockMovement_Direction_Matches_Turkish_Return_Semantics()
    {
        // Alıştan İade (ReturnToSupplier): goods leave warehouse (-1).
        Assert.Equal(-1, StockMovementType.ReturnToSupplier.Direction());
        // Satıştan İade (ReturnFromCustomer): goods return to warehouse (+1).
        Assert.Equal(1, StockMovementType.ReturnFromCustomer.Direction());
    }

    [Fact]
    public async Task InvoiceList_Filter_Separates_Return_And_Normal_Invoices()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new FinanceDbContext(options, new StubTenantContext());

        var sale = CreateInvoice(InvoiceType.Outgoing, InvoiceKind.Sale, "SAT001");
        var purchase = CreateInvoice(InvoiceType.Incoming, InvoiceKind.Sale, "ALI001");
        var purchaseReturn = CreateInvoice(InvoiceType.Outgoing, InvoiceKind.Return, "AID001");
        var salesReturn = CreateInvoice(InvoiceType.Incoming, InvoiceKind.Return, "SID001");

        db.Invoices.AddRange(sale, purchase, purchaseReturn, salesReturn);
        await db.SaveChangesAsync();

        var normalSales = await (await InvoiceList.FilterAsync(db, null, new InvoiceListFilter(InvoiceType: InvoiceType.Outgoing, IsReturn: false), CancellationToken.None)).ToListAsync();
        var normalPurchases = await (await InvoiceList.FilterAsync(db, null, new InvoiceListFilter(InvoiceType: InvoiceType.Incoming, IsReturn: false), CancellationToken.None)).ToListAsync();
        var purchaseReturns = await (await InvoiceList.FilterAsync(db, null, new InvoiceListFilter(InvoiceType: InvoiceType.Outgoing, IsReturn: true), CancellationToken.None)).ToListAsync();
        var salesReturns = await (await InvoiceList.FilterAsync(db, null, new InvoiceListFilter(InvoiceType: InvoiceType.Incoming, IsReturn: true), CancellationToken.None)).ToListAsync();

        Assert.Single(normalSales);
        Assert.Equal(sale.Id, normalSales[0].Id);

        Assert.Single(normalPurchases);
        Assert.Equal(purchase.Id, normalPurchases[0].Id);

        Assert.Single(purchaseReturns);
        Assert.Equal(purchaseReturn.Id, purchaseReturns[0].Id);

        Assert.Single(salesReturns);
        Assert.Equal(salesReturn.Id, salesReturns[0].Id);
    }

    [Fact]
    public void CsvColumns_Labels_All_Four_Invoice_Categories()
    {
        var directionColumn = InvoiceList.CsvColumns.First(c => c.Header == "Fatura Yönü");

        Assert.Equal("Satış", directionColumn.Value(InvoiceSummaryDto.From(CreateInvoice(InvoiceType.Outgoing, InvoiceKind.Sale, "1"))));
        Assert.Equal("Alış", directionColumn.Value(InvoiceSummaryDto.From(CreateInvoice(InvoiceType.Incoming, InvoiceKind.Sale, "2"))));
        Assert.Equal("Alıştan İade", directionColumn.Value(InvoiceSummaryDto.From(CreateInvoice(InvoiceType.Outgoing, InvoiceKind.Return, "3"))));
        Assert.Equal("Satıştan İade", directionColumn.Value(InvoiceSummaryDto.From(CreateInvoice(InvoiceType.Incoming, InvoiceKind.Return, "4"))));
    }

    private static Invoice CreateInvoice(InvoiceType type, InvoiceKind kind, string number)
    {
        var header = new InvoiceHeader(
            InvoiceDate: DateTime.UtcNow.Date,
            DocumentType: type == InvoiceType.Outgoing ? EDocumentType.EArchive : EDocumentType.None,
            Scenario: null,
            Kind: kind,
            Currency: CurrencyCodes.Default,
            ExchangeRate: 1m,
            CustomerId: null,
            Party: InvoiceParty.Empty with { TaxNumber = "1234567890", Name = "Test Cari", TaxOffice = "Kadıköy", City = "İstanbul", District = "Kadıköy" },
            ReturnInvoiceNumber: kind == InvoiceKind.Return ? "ORIG001" : null,
            ReturnInvoiceDate: kind == InvoiceKind.Return ? DateTime.UtcNow.Date.AddDays(-1) : null);

        var invoice = Invoice.Create(type, header);
        invoice.ReplaceLines([new InvoiceLineData(null, "Kalem", 1, 100, 20)]);
        invoice.Issue(number);
        return invoice;
    }
}
