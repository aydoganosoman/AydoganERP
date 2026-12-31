using Approvals.Application.Features.Requests.Commands.ApproveRequest;
using Approvals.Contracts.Enums;
using Approvals.Infrastructure.Data;
using Approvals.Infrastructure.Services;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Orders.Application.Features.Orders.Commands.CreateOrder;
using Orders.Application.Features.Orders.Commands.SubmitOrderForApproval;
using Orders.Application.Features.Orders.Dtos;
using Orders.Application.Features.Quotes.Commands.ConvertQuoteToOrder;
using Orders.Application.Features.Quotes.Commands.CreateQuote;
using Orders.Application.Features.Quotes.Commands.SubmitQuoteForApproval;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Contracts.Enums;
using Orders.Domain.Entities;
using Orders.Domain.Enums;
using Orders.Infrastructure.Data;

namespace AydoganERP.Tests;

public class OrdersModuleTests
{
    [Fact]
    public async Task CreateQuote_WithFreeTextProspectAndFreeTextLine_ComputesTotalsCorrectly()
    {
        var (ordersDb, approvalsDb, _, user) = CreateFixture();
        await using var _1 = ordersDb;
        await using var _2 = approvalsDb;

        var handler = new CreateQuoteCommandHandler(ordersDb, TenantOf(ordersDb));
        var command = new CreateQuoteCommand(
            DocumentNumber: "TEK-2026-0001",
            Direction: OrderDirection.Sales,
            QuoteDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            ValidUntil: new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc),
            CustomerId: null,
            ProspectName: "Potansiyel Müşteri A.Ş.",
            ProspectTaxNumber: "1234567890",
            ProspectPhone: "05320000000",
            ProspectEmail: "info@potansiyel.example",
            ProspectAddress: "İstanbul",
            Currency: "TRY",
            ExchangeRate: 1m,
            Notes: "İlk teklif",
            Lines:
            [
                new QuoteLineInput(
                    ProductId: null,
                    ProductCode: null,
                    Description: "Özel danışmanlık hizmeti",
                    UnitCode: null,
                    Quantity: 2m,
                    UnitPrice: 1000m,
                    DiscountRate: 10m,
                    VatRate: 20m)
            ]);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Null(result.CustomerId);
        Assert.Equal("Potansiyel Müşteri A.Ş.", result.ProspectName);
        Assert.Equal(QuoteStatus.Draft, result.Status);
        Assert.Equal(2000m, result.SubTotal);
        Assert.Equal(200m, result.DiscountTotal);
        Assert.Equal(360m, result.VatTotal);
        Assert.Equal(2160m, result.GrandTotal);
        Assert.Single(result.Lines);
        Assert.Null(result.Lines[0].ProductId);
        Assert.Equal("C62", result.Lines[0].UnitCode);
        Assert.NotNull(user.UserId);
    }

    [Fact]
    public async Task QuoteApprovalAndConversionFlow_GuardsUnapprovedAndConvertsApprovedQuoteToOrder()
    {
        var (ordersDb, approvalsDb, tenant, user) = CreateFixture();
        await using var _1 = ordersDb;
        await using var _2 = approvalsDb;

        var approvalService = new ApprovalSubmissionService(approvalsDb, tenant);

        var created = await new CreateQuoteCommandHandler(ordersDb, tenant).Handle(
            new CreateQuoteCommand(
                DocumentNumber: "TEK-2026-0002",
                Direction: OrderDirection.Sales,
                QuoteDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                ValidUntil: null,
                CustomerId: null,
                ProspectName: "Aday Ltd. Şti.",
                ProspectTaxNumber: null,
                ProspectPhone: null,
                ProspectEmail: null,
                ProspectAddress: "Ankara",
                Currency: "TRY",
                ExchangeRate: 1m,
                Notes: null,
                Lines:
                [
                    new QuoteLineInput(null, "HIZ-01", "Kurulum hizmeti", "C62", 3m, 500m, 0m, 20m)
                ]),
            CancellationToken.None);

        // Unapproved quote cannot be converted to order.
        var convertHandler = new ConvertQuoteToOrderCommandHandler(ordersDb);
        var unapprovedEx = await Assert.ThrowsAsync<DomainException>(
            () => convertHandler.Handle(new ConvertQuoteToOrderCommand(created.Id), CancellationToken.None));
        Assert.Contains("onaylanmış", unapprovedEx.Message, StringComparison.OrdinalIgnoreCase);

        // Submit quote for approval via Approvals module.
        var pending = await new SubmitQuoteForApprovalCommandHandler(ordersDb, approvalService, user)
            .Handle(new SubmitQuoteForApprovalCommand(created.Id), CancellationToken.None);

        Assert.Equal(QuoteStatus.PendingApproval, pending.Status);
        Assert.NotNull(pending.ApprovalRequestId);

        // Approve the request in Approvals module and apply completion to Quote.
        var approvalResult = await new ApproveRequestCommandHandler(approvalsDb, user)
            .Handle(new ApproveRequestCommand(pending.ApprovalRequestId!.Value, "Onaylandı"), CancellationToken.None);
        Assert.Equal(Approvals.Domain.Enums.ApprovalRequestStatus.Approved, approvalResult.Status);

        var trackedQuote = await ordersDb.Quotes.Include(q => q.Lines).SingleAsync(q => q.Id == created.Id);
        trackedQuote.MarkApproved(user.UserId!.Value, approvalResult.CompletedAtUtc!.Value);
        await ordersDb.SaveChangesAsync();

        // Now conversion succeeds and marks quote Converted.
        var order = await convertHandler.Handle(
            new ConvertQuoteToOrderCommand(created.Id, OrderDocumentNumber: "SIP-2026-0002"),
            CancellationToken.None);

        Assert.Equal("SIP-2026-0002", order.DocumentNumber);
        Assert.Equal(created.Id, order.SourceQuoteId);
        Assert.Equal(OrderSourceChannel.QuoteConversion, order.SourceChannel);
        Assert.Equal(OrderStatus.Draft, order.Status);
        Assert.Equal(created.GrandTotal, order.GrandTotal);
        Assert.Single(order.Lines);

        var updatedQuote = await ordersDb.Quotes.AsNoTracking().SingleAsync(q => q.Id == created.Id);
        Assert.Equal(QuoteStatus.Converted, updatedQuote.Status);
        Assert.Equal(order.Id, updatedQuote.ConvertedOrderId);
    }

    [Fact]
    public async Task OrderEcommerceMetadata_ApprovalGuardAndInvoiceFulfillmentTransitions()
    {
        var (ordersDb, approvalsDb, tenant, user) = CreateFixture();
        await using var _1 = ordersDb;
        await using var _2 = approvalsDb;

        var approvalService = new ApprovalSubmissionService(approvalsDb, tenant);

        var created = await new CreateOrderCommandHandler(ordersDb, tenant).Handle(
            new CreateOrderCommand(
                DocumentNumber: "SIP-TY-0001",
                Direction: OrderDirection.Sales,
                OrderDate: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
                ExpectedDeliveryDate: new DateTime(2027, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                SourceQuoteId: null,
                CustomerId: null,
                ProspectName: "Trendyol Müşterisi",
                ProspectTaxNumber: null,
                ProspectPhone: null,
                ProspectEmail: null,
                ProspectAddress: "İzmir",
                Currency: "TRY",
                ExchangeRate: 1m,
                WarehouseId: Guid.NewGuid(),
                ReserveStockOnApproval: true,
                SourceChannel: OrderSourceChannel.Trendyol,
                ExternalOrderId: "TY-987654321",
                ExternalOrderNumber: "987654321",
                IntegrationConnectionId: Guid.NewGuid(),
                CargoCompany: "Yurtiçi Kargo",
                CargoTrackingNumber: "YK123456",
                ShippingAddress: "İzmir Konak",
                Notes: "Pazaryeri siparişi",
                Lines:
                [
                    new OrderLineInput(Guid.NewGuid(), "URN-1", "Ürün 1", "C62", 5m, 100m, 0m, 20m)
                ]),
            CancellationToken.None);

        Assert.Equal(OrderSourceChannel.Trendyol, created.SourceChannel);
        Assert.Equal("TY-987654321", created.ExternalOrderId);
        Assert.Equal(OrderStatus.Draft, created.Status);

        var orderEntity = await ordersDb.Orders.Include(o => o.Lines).SingleAsync(o => o.Id == created.Id);

        // Unapproved order fails EnsureConvertible().
        var ex = Assert.Throws<DomainException>(() => orderEntity.EnsureConvertible());
        Assert.Contains("Onaylanmamış sipariş", ex.Message, StringComparison.OrdinalIgnoreCase);

        // Submit and approve via Approvals module.
        var submitted = await new SubmitOrderForApprovalCommandHandler(ordersDb, approvalService, user)
            .Handle(new SubmitOrderForApprovalCommand(created.Id), CancellationToken.None);
        Assert.Equal(OrderStatus.PendingApproval, submitted.Status);

        var approvalRecord = await approvalsDb.ApprovalRequests
            .AsNoTracking()
            .SingleAsync(r => r.Id == submitted.ApprovalRequestId!.Value);
        Assert.Equal(ApprovalDocumentType.SalesOrder, approvalRecord.DocumentType);

        var approved = await new ApproveRequestCommandHandler(approvalsDb, user)
            .Handle(new ApproveRequestCommand(submitted.ApprovalRequestId!.Value), CancellationToken.None);
        orderEntity.MarkApproved(user.UserId!.Value, approved.CompletedAtUtc!.Value);

        orderEntity.EnsureConvertible();
        Assert.Equal(OrderStatus.Approved, orderEntity.Status);

        // Partial invoice -> PartiallyFulfilled.
        var lineId = orderEntity.Lines[0].Id;
        orderEntity.RecordInvoice(lineId, 2m, DateTime.UtcNow);
        Assert.Equal(OrderStatus.PartiallyFulfilled, orderEntity.Status);
        Assert.Equal(2m, orderEntity.Lines[0].InvoicedQuantity);
        Assert.Equal(3m, orderEntity.Lines[0].RemainingInvoiceQuantity);

        // Remaining invoice -> Completed.
        orderEntity.RecordInvoice(lineId, 3m, DateTime.UtcNow);
        Assert.Equal(OrderStatus.Completed, orderEntity.Status);
        Assert.Equal(5m, orderEntity.Lines[0].InvoicedQuantity);
        Assert.Equal(0m, orderEntity.Lines[0].RemainingInvoiceQuantity);
    }

    private static MutableTenantContext TenantOf(OrdersDbContext db) =>
        (MutableTenantContext)typeof(OrdersDbContext).BaseType!
            .GetField("_tenantContext", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(db)!;

    private static (OrdersDbContext OrdersDb, ApprovalsDbContext ApprovalsDb, MutableTenantContext Tenant, StubCurrentUserService User)
        CreateFixture()
    {
        var tenant = new MutableTenantContext();
        tenant.SetTenant(Guid.NewGuid());
        tenant.SetCompany(Guid.NewGuid());
        tenant.SetBranch(Guid.NewGuid());

        var ordersOptions = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var approvalsOptions = new DbContextOptionsBuilder<ApprovalsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var ordersDb = new OrdersDbContext(ordersOptions, tenant);
        var approvalsDb = new ApprovalsDbContext(approvalsOptions, tenant);
        var user = new StubCurrentUserService(Guid.NewGuid());
        return (ordersDb, approvalsDb, tenant, user);
    }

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
