using Approvals.Application.Features.Requests.Commands.ApproveRequest;
using Approvals.Infrastructure.Data;
using Approvals.Infrastructure.Services;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Features.Despatches.Queries.GetDespatchById;
using Finance.Application.Features.Invoices.Queries.GetInvoiceById;
using Finance.Domain.Enums;
using Finance.Infrastructure.Data;
using Finance.Infrastructure.Services;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Orders.Application.Features.Orders.Commands.CancelOrder;
using Orders.Application.Features.Orders.Commands.ConvertOrdersToDespatch;
using Orders.Application.Features.Orders.Commands.ConvertOrdersToInvoice;
using Orders.Application.Features.Orders.Commands.CreateOrder;
using Orders.Application.Features.Orders.Commands.ReserveOrderStock;
using Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;
using Orders.Application.Features.Orders.Common;
using Orders.Application.Features.Orders.Dtos;
using Orders.Application.Features.Orders.Queries.GetOrderById;
using Orders.Contracts.Enums;
using Orders.Domain.Enums;
using Orders.Infrastructure.Data;
using Orders.Infrastructure.Services;

namespace AydoganERP.Tests;

public class OrdersWorkflowTests
{
    [Fact]
    public async Task ReserveOrderStock_CreatesReservationAndReducesAvailableWhileOnHandUnchanged()
    {
        var fixture = CreateFixture();
        await using var _1 = fixture.OrdersDb;
        await using var _2 = fixture.ApprovalsDb;
        await using var _3 = fixture.InventoryDb;
        await using var _4 = fixture.FinanceDb;

        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouse = Warehouse.Create(warehouseId, "WH-1", new WarehouseData("Ana Depo"));
        warehouse.BranchId = fixture.Tenant.BranchId!.Value;
        var initialStock = new WarehouseStock(Guid.NewGuid(), warehouseId, productId, onHandQuantity: 20m)
        {
            BranchId = fixture.Tenant.BranchId!.Value
        };
        fixture.InventoryDb.Warehouses.Add(warehouse);
        fixture.InventoryDb.WarehouseStocks.Add(initialStock);
        await fixture.InventoryDb.SaveChangesAsync();

        var order = await CreateAndApproveOrderAsync(
            fixture,
            documentNumber: "SIP-RSV-001",
            customerId: Guid.NewGuid(),
            prospectName: "Müşteri A",
            warehouseId: warehouseId,
            productId: productId,
            quantity: 7m,
            unitPrice: 100m,
            reserveStockOnApproval: true);

        var stockService = new StockReservationService(fixture.InventoryDb);
        var reserved = await new ReserveOrderStockCommandHandler(fixture.OrdersDb, stockService)
            .Handle(new ReserveOrderStockCommand(order.Id), CancellationToken.None);

        Assert.True(reserved.IsStockReserved);

        var stock = await fixture.InventoryDb.WarehouseStocks.AsNoTracking()
            .SingleAsync(s => s.WarehouseId == warehouseId && s.ProductId == productId);
        Assert.Equal(20m, stock.OnHandQuantity);
        Assert.Equal(7m, stock.ReservedQuantity);
        Assert.Equal(13m, stock.AvailableQuantity);

        var reservation = await fixture.InventoryDb.StockReservations.AsNoTracking()
            .SingleAsync(r => r.ReferenceType == "SalesOrder" && r.ReferenceId == order.Id);
        Assert.Equal(StockReservationStatus.Active, reservation.Status);
        Assert.Equal(7m, reservation.Quantity);
        Assert.Equal(warehouseId, reservation.WarehouseId);
        Assert.Equal(productId, reservation.ProductId);
    }

    [Fact]
    public async Task ConvertTwoApprovedOrdersToOneInvoice_LinksBothOrdersConsumesReservationsAndPopulatesLinkedOrders()
    {
        var fixture = CreateFixture();
        await using var _1 = fixture.OrdersDb;
        await using var _2 = fixture.ApprovalsDb;
        await using var _3 = fixture.InventoryDb;
        await using var _4 = fixture.FinanceDb;

        var warehouseId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var product1 = Guid.NewGuid();
        var product2 = Guid.NewGuid();

        var warehouse = Warehouse.Create(warehouseId, "WH-1", new WarehouseData("Merkez Depo"));
        warehouse.BranchId = fixture.Tenant.BranchId!.Value;
        fixture.InventoryDb.Warehouses.Add(warehouse);
        fixture.InventoryDb.WarehouseStocks.AddRange(
            new WarehouseStock(Guid.NewGuid(), warehouseId, product1, onHandQuantity: 15m) { BranchId = fixture.Tenant.BranchId!.Value },
            new WarehouseStock(Guid.NewGuid(), warehouseId, product2, onHandQuantity: 10m) { BranchId = fixture.Tenant.BranchId!.Value });
        await fixture.InventoryDb.SaveChangesAsync();

        var order1 = await CreateAndApproveOrderAsync(
            fixture,
            documentNumber: "SIP-2026-101",
            customerId: customerId,
            prospectName: "Büyük Müşteri A.Ş.",
            warehouseId: warehouseId,
            productId: product1,
            quantity: 5m,
            unitPrice: 200m,
            reserveStockOnApproval: true);

        var order2 = await CreateAndApproveOrderAsync(
            fixture,
            documentNumber: "SIP-2026-102",
            customerId: customerId,
            prospectName: "Büyük Müşteri A.Ş.",
            warehouseId: warehouseId,
            productId: product2,
            quantity: 4m,
            unitPrice: 300m,
            reserveStockOnApproval: true);

        var stockService = new StockReservationService(fixture.InventoryDb);
        var reserveHandler = new ReserveOrderStockCommandHandler(fixture.OrdersDb, stockService);
        await reserveHandler.Handle(new ReserveOrderStockCommand(order1.Id), CancellationToken.None);
        await reserveHandler.Handle(new ReserveOrderStockCommand(order2.Id), CancellationToken.None);

        var converter = new OrderDocumentConverter(fixture.FinanceDb);
        var convertResult = await new ConvertOrdersToInvoiceCommandHandler(fixture.OrdersDb, converter, stockService)
            .Handle(
                new ConvertOrdersToInvoiceCommand(
                    OrderIds: [order1.Id, order2.Id],
                    InvoiceDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                    Notes: "Birleştirilmiş fatura"),
                CancellationToken.None);

        Assert.Equal(2, convertResult.LinkedOrderCount);
        Assert.NotEqual(Guid.Empty, convertResult.InvoiceId);

        // Draft invoice created in FinanceDbContext with 2 lines and combined OrderNumber.
        var invoice = await fixture.FinanceDb.Invoices.AsNoTracking()
            .Include(i => i.Lines)
            .SingleAsync(i => i.Id == convertResult.InvoiceId);
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Equal(InvoiceType.Outgoing, invoice.InvoiceType);
        Assert.Equal(2, invoice.Lines.Count);
        Assert.Contains("SIP-2026-101", invoice.OrderNumber);
        Assert.Contains("SIP-2026-102", invoice.OrderNumber);

        // Both orders are Completed and links created.
        var updatedOrder1 = await fixture.OrdersDb.Orders.AsNoTracking().SingleAsync(o => o.Id == order1.Id);
        var updatedOrder2 = await fixture.OrdersDb.Orders.AsNoTracking().SingleAsync(o => o.Id == order2.Id);
        Assert.Equal(OrderStatus.Completed, updatedOrder1.Status);
        Assert.Equal(OrderStatus.Completed, updatedOrder2.Status);
        Assert.False(updatedOrder1.IsStockReserved);
        Assert.False(updatedOrder2.IsStockReserved);

        var links = await fixture.OrdersDb.OrderDocumentLinks.AsNoTracking()
            .Where(l => l.TargetDocumentType == OrderTargetDocumentType.Invoice && l.TargetDocumentId == convertResult.InvoiceId)
            .ToListAsync();
        Assert.Equal(2, links.Count);

        // Both stock reservations consumed and ReservedQuantity back to 0.
        var stock1 = await fixture.InventoryDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductId == product1);
        var stock2 = await fixture.InventoryDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductId == product2);
        Assert.Equal(0m, stock1.ReservedQuantity);
        Assert.Equal(15m, stock1.AvailableQuantity);
        Assert.Equal(0m, stock2.ReservedQuantity);
        Assert.Equal(10m, stock2.AvailableQuantity);

        var consumedReservations = await fixture.InventoryDb.StockReservations.AsNoTracking()
            .Where(r => r.ReferenceType == "SalesOrder" && (r.ReferenceId == order1.Id || r.ReferenceId == order2.Id))
            .ToListAsync();
        Assert.All(consumedReservations, r => Assert.Equal(StockReservationStatus.Consumed, r.Status));

        // GetInvoiceByIdQueryHandler returns LinkedOrders containing both orders.
        var orderLinkReader = new OrderLinkReader(fixture.OrdersDb);
        var invoiceDto = await new GetInvoiceByIdQueryHandler(fixture.FinanceDb, orderLinkReader)
            .Handle(new GetInvoiceByIdQuery(convertResult.InvoiceId), CancellationToken.None);

        Assert.NotNull(invoiceDto.LinkedOrders);
        Assert.Equal(2, invoiceDto.LinkedOrders!.Count);
        Assert.Contains(invoiceDto.LinkedOrders, o => o.OrderId == order1.Id && o.OrderNumber == "SIP-2026-101");
        Assert.Contains(invoiceDto.LinkedOrders, o => o.OrderId == order2.Id && o.OrderNumber == "SIP-2026-102");
    }

    [Fact]
    public async Task PartialInvoiceAndDespatchConversion_SplitsReservationAndSetsPartiallyFulfilled()
    {
        var fixture = CreateFixture();
        await using var _1 = fixture.OrdersDb;
        await using var _2 = fixture.ApprovalsDb;
        await using var _3 = fixture.InventoryDb;
        await using var _4 = fixture.FinanceDb;

        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouse = Warehouse.Create(warehouseId, "WH-P", new WarehouseData("Kısmi Depo"));
        warehouse.BranchId = fixture.Tenant.BranchId!.Value;
        fixture.InventoryDb.Warehouses.Add(warehouse);
        fixture.InventoryDb.WarehouseStocks.Add(
            new WarehouseStock(Guid.NewGuid(), warehouseId, productId, onHandQuantity: 20m) { BranchId = fixture.Tenant.BranchId!.Value });
        await fixture.InventoryDb.SaveChangesAsync();

        var order = await CreateAndApproveOrderAsync(
            fixture,
            documentNumber: "SIP-PART-01",
            customerId: Guid.NewGuid(),
            prospectName: "Kısmi Müşteri",
            warehouseId: warehouseId,
            productId: productId,
            quantity: 10m,
            unitPrice: 50m,
            reserveStockOnApproval: true);

        var stockService = new StockReservationService(fixture.InventoryDb);
        await new ReserveOrderStockCommandHandler(fixture.OrdersDb, stockService)
            .Handle(new ReserveOrderStockCommand(order.Id), CancellationToken.None);

        var converter = new OrderDocumentConverter(fixture.FinanceDb);
        var lineId = order.Lines[0].Id;

        // Partial invoice for 4 of 10.
        await new ConvertOrdersToInvoiceCommandHandler(fixture.OrdersDb, converter, stockService)
            .Handle(
                new ConvertOrdersToInvoiceCommand(
                    OrderIds: [order.Id],
                    LineQuantities: [new OrderLineConversionQuantity(lineId, 4m)]),
                CancellationToken.None);

        var afterPartial = await fixture.OrdersDb.Orders.AsNoTracking().Include(o => o.Lines).SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.PartiallyFulfilled, afterPartial.Status);
        Assert.True(afterPartial.IsStockReserved);
        Assert.Equal(4m, afterPartial.Lines[0].InvoicedQuantity);
        Assert.Equal(6m, afterPartial.Lines[0].RemainingInvoiceQuantity);

        var stockAfterPartial = await fixture.InventoryDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductId == productId);
        Assert.Equal(6m, stockAfterPartial.ReservedQuantity);
        Assert.Equal(14m, stockAfterPartial.AvailableQuantity);

        var activeRemainder = await fixture.InventoryDb.StockReservations.AsNoTracking()
            .Where(r => r.ReferenceId == order.Id && r.Status == StockReservationStatus.Active)
            .ToListAsync();
        Assert.Single(activeRemainder);
        Assert.Equal(6m, activeRemainder[0].Quantity);

        // Despatch conversion links to despatch DTO as well.
        var despatchResult = await new ConvertOrdersToDespatchCommandHandler(fixture.OrdersDb, converter, stockService)
            .Handle(
                new ConvertOrdersToDespatchCommand(
                    OrderIds: [order.Id],
                    LineQuantities: [new OrderLineConversionQuantity(lineId, 6m)]),
                CancellationToken.None);

        var despatchDto = await new GetDespatchByIdQueryHandler(fixture.FinanceDb, new OrderLinkReader(fixture.OrdersDb))
            .Handle(new GetDespatchByIdQuery(despatchResult.DespatchId), CancellationToken.None);

        Assert.NotNull(despatchDto.LinkedOrders);
        Assert.Single(despatchDto.LinkedOrders!);
        Assert.Equal(order.Id, despatchDto.LinkedOrders![0].OrderId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConvertUnapprovedOrder_IsRejectedWithTurkishErrorMessage(bool submitPending)
    {
        var fixture = CreateFixture();
        await using var _1 = fixture.OrdersDb;
        await using var _2 = fixture.ApprovalsDb;
        await using var _3 = fixture.InventoryDb;
        await using var _4 = fixture.FinanceDb;

        var order = await new CreateOrderCommandHandler(fixture.OrdersDb, fixture.Tenant).Handle(
            new CreateOrderCommand(
                DocumentNumber: submitPending ? "SIP-PND-001" : "SIP-DRF-001",
                Direction: OrderDirection.Sales,
                OrderDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                ExpectedDeliveryDate: null,
                SourceQuoteId: null,
                CustomerId: Guid.NewGuid(),
                ProspectName: "Onaysız Müşteri",
                ProspectTaxNumber: null,
                ProspectPhone: null,
                ProspectEmail: null,
                ProspectAddress: null,
                Currency: "TRY",
                ExchangeRate: 1m,
                WarehouseId: null,
                ReserveStockOnApproval: false,
                SourceChannel: OrderSourceChannel.Manual,
                ExternalOrderId: null,
                ExternalOrderNumber: null,
                IntegrationConnectionId: null,
                CargoCompany: null,
                CargoTrackingNumber: null,
                ShippingAddress: null,
                Notes: null,
                Lines: [new OrderLineInput(Guid.NewGuid(), "U-1", "Ürün", "C62", 1m, 100m, 0m, 20m)]),
            CancellationToken.None);

        if (submitPending)
        {
            var approvalService = new ApprovalSubmissionService(fixture.ApprovalsDb, fixture.Tenant);
            await new SubmitOrderForApprovalCommandHandler(fixture.OrdersDb, approvalService, fixture.User)
                .Handle(new SubmitOrderForApprovalCommand(order.Id), CancellationToken.None);
        }

        var converter = new OrderDocumentConverter(fixture.FinanceDb);
        var ex = await Assert.ThrowsAsync<DomainException>(() =>
            new ConvertOrdersToInvoiceCommandHandler(fixture.OrdersDb, converter)
                .Handle(new ConvertOrdersToInvoiceCommand([order.Id]), CancellationToken.None));

        Assert.Contains("Onaylanmamış", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CancelReservedOrder_ReleasesReservationAndRestoresAvailableQuantity()
    {
        var fixture = CreateFixture();
        await using var _1 = fixture.OrdersDb;
        await using var _2 = fixture.ApprovalsDb;
        await using var _3 = fixture.InventoryDb;
        await using var _4 = fixture.FinanceDb;

        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var warehouse = Warehouse.Create(warehouseId, "WH-C", new WarehouseData("İptal Depo"));
        warehouse.BranchId = fixture.Tenant.BranchId!.Value;
        fixture.InventoryDb.Warehouses.Add(warehouse);
        fixture.InventoryDb.WarehouseStocks.Add(
            new WarehouseStock(Guid.NewGuid(), warehouseId, productId, onHandQuantity: 12m) { BranchId = fixture.Tenant.BranchId!.Value });
        await fixture.InventoryDb.SaveChangesAsync();

        var order = await CreateAndApproveOrderAsync(
            fixture,
            documentNumber: "SIP-CNL-001",
            customerId: Guid.NewGuid(),
            prospectName: "İptal Müşteri",
            warehouseId: warehouseId,
            productId: productId,
            quantity: 5m,
            unitPrice: 150m,
            reserveStockOnApproval: true);

        var stockService = new StockReservationService(fixture.InventoryDb);
        await new ReserveOrderStockCommandHandler(fixture.OrdersDb, stockService)
            .Handle(new ReserveOrderStockCommand(order.Id), CancellationToken.None);

        var stockBeforeCancel = await fixture.InventoryDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductId == productId);
        Assert.Equal(7m, stockBeforeCancel.AvailableQuantity);
        Assert.Equal(5m, stockBeforeCancel.ReservedQuantity);

        var approvalService = new ApprovalSubmissionService(fixture.ApprovalsDb, fixture.Tenant);
        var cancelled = await new CancelOrderCommandHandler(fixture.OrdersDb, approvalService, fixture.User, stockService)
            .Handle(new CancelOrderCommand(order.Id, "Müşteri vazgeçti"), CancellationToken.None);

        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.False(cancelled.IsStockReserved);

        var stockAfterCancel = await fixture.InventoryDb.WarehouseStocks.AsNoTracking().SingleAsync(s => s.ProductId == productId);
        Assert.Equal(12m, stockAfterCancel.OnHandQuantity);
        Assert.Equal(0m, stockAfterCancel.ReservedQuantity);
        Assert.Equal(12m, stockAfterCancel.AvailableQuantity);

        var reservation = await fixture.InventoryDb.StockReservations.AsNoTracking()
            .SingleAsync(r => r.ReferenceType == "SalesOrder" && r.ReferenceId == order.Id);
        Assert.Equal(StockReservationStatus.Released, reservation.Status);
        Assert.Equal("Müşteri vazgeçti", reservation.Notes);
    }

    private static async Task<OrderDetailDto> CreateAndApproveOrderAsync(
        TestFixture fixture,
        string documentNumber,
        Guid customerId,
        string prospectName,
        Guid warehouseId,
        Guid productId,
        decimal quantity,
        decimal unitPrice,
        bool reserveStockOnApproval)
    {
        var approvalService = new ApprovalSubmissionService(fixture.ApprovalsDb, fixture.Tenant);

        var created = await new CreateOrderCommandHandler(fixture.OrdersDb, fixture.Tenant).Handle(
            new CreateOrderCommand(
                DocumentNumber: documentNumber,
                Direction: OrderDirection.Sales,
                OrderDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                ExpectedDeliveryDate: null,
                SourceQuoteId: null,
                CustomerId: customerId,
                ProspectName: prospectName,
                ProspectTaxNumber: "1234567890",
                ProspectPhone: null,
                ProspectEmail: null,
                ProspectAddress: "İstanbul",
                Currency: "TRY",
                ExchangeRate: 1m,
                WarehouseId: warehouseId,
                ReserveStockOnApproval: reserveStockOnApproval,
                SourceChannel: OrderSourceChannel.Manual,
                ExternalOrderId: null,
                ExternalOrderNumber: null,
                IntegrationConnectionId: null,
                CargoCompany: null,
                CargoTrackingNumber: null,
                ShippingAddress: null,
                Notes: null,
                Lines:
                [
                    new OrderLineInput(productId, "PRD-01", "Test Ürünü", "C62", quantity, unitPrice, 0m, 20m)
                ]),
            CancellationToken.None);

        var pending = await new SubmitOrderForApprovalCommandHandler(fixture.OrdersDb, approvalService, fixture.User)
            .Handle(new SubmitOrderForApprovalCommand(created.Id), CancellationToken.None);

        var approved = await new ApproveRequestCommandHandler(fixture.ApprovalsDb, fixture.User)
            .Handle(new ApproveRequestCommand(pending.ApprovalRequestId!.Value), CancellationToken.None);

        var tracked = await fixture.OrdersDb.Orders.Include(o => o.Lines).SingleAsync(o => o.Id == created.Id);
        tracked.MarkApproved(fixture.User.UserId!.Value, approved.CompletedAtUtc!.Value);
        await fixture.OrdersDb.SaveChangesAsync();

        return await new GetOrderByIdQueryHandler(fixture.OrdersDb)
            .Handle(new GetOrderByIdQuery(tracked.Id), CancellationToken.None);
    }

    private sealed record TestFixture(
        OrdersDbContext OrdersDb,
        ApprovalsDbContext ApprovalsDb,
        InventoryDbContext InventoryDb,
        FinanceDbContext FinanceDb,
        MutableTenantContext Tenant,
        StubCurrentUserService User);

    private static TestFixture CreateFixture()
    {
        var tenant = new MutableTenantContext();
        tenant.SetTenant(Guid.NewGuid());
        tenant.SetCompany(Guid.NewGuid());
        tenant.SetBranch(Guid.NewGuid());

        var ordersDb = new OrdersDbContext(CreateOptions<OrdersDbContext>(), tenant);
        var approvalsDb = new ApprovalsDbContext(CreateOptions<ApprovalsDbContext>(), tenant);
        var inventoryDb = new InventoryDbContext(CreateOptions<InventoryDbContext>(), tenant);
        var financeDb = new FinanceDbContext(CreateOptions<FinanceDbContext>(), tenant);
        var user = new StubCurrentUserService(Guid.NewGuid());

        return new TestFixture(ordersDb, approvalsDb, inventoryDb, financeDb, tenant, user);
    }

    private static DbContextOptions<T> CreateOptions<T>() where T : DbContext =>
        new DbContextOptionsBuilder<T>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

    private sealed class MutableTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? BranchId { get; private set; }
        public bool IsAllBranchesScope { get; private set; }

        public void SetTenant(Guid tenantId) => TenantId = tenantId;
        public void SetCompany(Guid companyId) => CompanyId = companyId;
        public void SetBranch(Guid branchId) { BranchId = branchId; IsAllBranchesScope = false; }
        public void SetAllBranchesScope() { BranchId = null; IsAllBranchesScope = true; }
    }

    private sealed class StubCurrentUserService(Guid userId) : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "test@aydogan.local";
        public Guid? UserId => userId;
        public bool IsSuperAdmin => false;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => false;
    }
}
