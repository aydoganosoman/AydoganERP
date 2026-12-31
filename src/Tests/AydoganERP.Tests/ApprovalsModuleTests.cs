using System.Text.Json;
using Approvals.Application.Features.Requests.Commands.ApproveRequest;
using Approvals.Application.Features.Requests.Commands.RejectRequest;
using Approvals.Contracts;
using Approvals.Contracts.Enums;
using Approvals.Contracts.Events;
using Approvals.Domain.Entities;
using Approvals.Domain.Enums;
using Approvals.Infrastructure.Data;
using Approvals.Infrastructure.Services;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AydoganERP.Tests;

public class ApprovalsModuleTests
{
    [Fact]
    public async Task SingleStepDefaultApproval_NoPolicy_ApprovesAndWritesOutboxEvent()
    {
        var (db, tenant, user) = CreateFixture();
        await using var _ = db;

        var service = new ApprovalSubmissionService(db, tenant);
        var documentId = Guid.NewGuid();
        var submission = await service.SubmitAsync(
            new SubmitApprovalInput(
                ApprovalDocumentType.SalesQuote,
                documentId,
                "TEK-2026-0001",
                "Test müşteri teklifi",
                12500.50m,
                "TRY",
                user.UserId!.Value));

        Assert.Null(submission.PolicyId);
        Assert.Equal(1, submission.TotalSteps);

        var handler = new ApproveRequestCommandHandler(db, user);
        var detail = await handler.Handle(new ApproveRequestCommand(submission.RequestId, "Uygun"), CancellationToken.None);

        Assert.Equal(ApprovalRequestStatus.Approved, detail.Status);
        Assert.Equal(1, detail.CurrentStepOrder);
        Assert.Equal(1, detail.TotalSteps);
        Assert.NotNull(detail.CompletedAtUtc);
        Assert.Equal(user.UserId, detail.CompletedByUserId);
        Assert.Equal(2, detail.Decisions.Count);
        Assert.Equal(ApprovalActionType.Submitted, detail.Decisions[0].Action);
        Assert.Equal(ApprovalActionType.Approved, detail.Decisions[1].Action);

        var outbox = await db.OutboxMessages.SingleAsync();
        var evt = JsonSerializer.Deserialize<ApprovalCompletedIntegrationEvent>(outbox.Payload);
        Assert.NotNull(evt);
        Assert.Equal(submission.RequestId, evt!.RequestId);
        Assert.Equal(ApprovalDocumentType.SalesQuote, evt.DocumentType);
        Assert.Equal(documentId, evt.DocumentId);
        Assert.True(evt.IsApproved);
        Assert.Equal(user.UserId, evt.DecidedByUserId);
        Assert.Equal("Uygun", evt.Reason);
    }

    [Fact]
    public async Task MultiStepPolicyRouting_Step1StaysPendingWithoutOutbox_Step2CompletesAndWritesOutbox()
    {
        var (db, tenant, user) = CreateFixture();
        await using var _ = db;

        var policy = ApprovalPolicy.Create(
            Guid.NewGuid(),
            tenant.TenantId!.Value,
            tenant.CompanyId!.Value,
            "Yüksek Tutar Satış Siparişi",
            ApprovalDocumentType.SalesOrder,
            minAmount: 10000m,
            maxAmount: 100000m,
            currency: "TRY",
            branchId: null,
            isActive: true,
            priority: 10,
            steps:
            [
                new ApprovalPolicyStepSpec("Şube Müdürü", ApproverRoleName: "BranchManager"),
                new ApprovalPolicyStepSpec("Genel Müdür", ApproverRoleName: "GeneralManager")
            ],
            nowUtc: DateTime.UtcNow);
        db.ApprovalPolicies.Add(policy);
        await db.SaveChangesAsync();

        var service = new ApprovalSubmissionService(db, tenant);
        var documentId = Guid.NewGuid();
        var submission = await service.SubmitAsync(
            new SubmitApprovalInput(
                ApprovalDocumentType.SalesOrder,
                documentId,
                "SIP-2026-0042",
                "Yüksek tutarlı sipariş",
                50000m,
                "try",
                user.UserId!.Value));

        Assert.Equal(policy.Id, submission.PolicyId);
        Assert.Equal(2, submission.TotalSteps);

        var approver1 = new StubCurrentUserService(Guid.NewGuid());
        var approver2 = new StubCurrentUserService(Guid.NewGuid());

        var afterStep1 = await new ApproveRequestCommandHandler(db, approver1)
            .Handle(new ApproveRequestCommand(submission.RequestId, "1. adım onay"), CancellationToken.None);

        Assert.Equal(ApprovalRequestStatus.Pending, afterStep1.Status);
        Assert.Equal(2, afterStep1.CurrentStepOrder);
        Assert.Equal(2, afterStep1.TotalSteps);
        Assert.Null(afterStep1.CompletedAtUtc);
        Assert.Empty(await db.OutboxMessages.ToListAsync());

        var afterStep2 = await new ApproveRequestCommandHandler(db, approver2)
            .Handle(new ApproveRequestCommand(submission.RequestId, "Son onay"), CancellationToken.None);

        Assert.Equal(ApprovalRequestStatus.Approved, afterStep2.Status);
        Assert.Equal(2, afterStep2.CurrentStepOrder);
        Assert.NotNull(afterStep2.CompletedAtUtc);
        Assert.Equal(approver2.UserId, afterStep2.CompletedByUserId);
        Assert.Equal(3, afterStep2.Decisions.Count);

        var outbox = await db.OutboxMessages.SingleAsync();
        var evt = JsonSerializer.Deserialize<ApprovalCompletedIntegrationEvent>(outbox.Payload);
        Assert.NotNull(evt);
        Assert.True(evt!.IsApproved);
        Assert.Equal(approver2.UserId, evt.DecidedByUserId);
        Assert.Equal("Son onay", evt.Reason);
    }

    [Fact]
    public async Task RejectOnStep1_ImmediatelyRejectsAndWritesOutboxEventWithReason()
    {
        var (db, tenant, user) = CreateFixture();
        await using var _ = db;

        var policy = ApprovalPolicy.Create(
            Guid.NewGuid(),
            tenant.TenantId!.Value,
            tenant.CompanyId!.Value,
            "Satınalma Faturası Onayı",
            ApprovalDocumentType.PurchaseInvoice,
            minAmount: null,
            maxAmount: null,
            currency: null,
            branchId: null,
            isActive: true,
            priority: 5,
            steps:
            [
                new ApprovalPolicyStepSpec("Muhasebe"),
                new ApprovalPolicyStepSpec("CFO")
            ],
            nowUtc: DateTime.UtcNow);
        db.ApprovalPolicies.Add(policy);
        await db.SaveChangesAsync();

        var service = new ApprovalSubmissionService(db, tenant);
        var documentId = Guid.NewGuid();
        var submission = await service.SubmitAsync(
            new SubmitApprovalInput(
                ApprovalDocumentType.PurchaseInvoice,
                documentId,
                "ALF-2026-0007",
                "Alış faturası",
                1500m,
                "EUR",
                user.UserId!.Value));

        var rejector = new StubCurrentUserService(Guid.NewGuid());
        var detail = await new RejectRequestCommandHandler(db, rejector)
            .Handle(new RejectRequestCommand(submission.RequestId, "Fatura tutarı hatalı"), CancellationToken.None);

        Assert.Equal(ApprovalRequestStatus.Rejected, detail.Status);
        Assert.Equal("Fatura tutarı hatalı", detail.RejectionReason);
        Assert.NotNull(detail.CompletedAtUtc);
        Assert.Equal(rejector.UserId, detail.CompletedByUserId);
        Assert.Equal(ApprovalActionType.Rejected, detail.Decisions.Last().Action);

        var outbox = await db.OutboxMessages.SingleAsync();
        var evt = JsonSerializer.Deserialize<ApprovalCompletedIntegrationEvent>(outbox.Payload);
        Assert.NotNull(evt);
        Assert.False(evt!.IsApproved);
        Assert.Equal("Fatura tutarı hatalı", evt.Reason);
        Assert.Equal(rejector.UserId, evt.DecidedByUserId);
    }

    [Fact]
    public async Task SubmitAsync_WhenPendingRequestAlreadyExists_ThrowsDomainException()
    {
        var (db, tenant, user) = CreateFixture();
        await using var _ = db;

        var service = new ApprovalSubmissionService(db, tenant);
        var documentId = Guid.NewGuid();
        var input = new SubmitApprovalInput(
            ApprovalDocumentType.Payment,
            documentId,
            "ODM-2026-0011",
            "Tedarikçi ödemesi",
            7500m,
            "TRY",
            user.UserId!.Value);

        await service.SubmitAsync(input);

        var ex = await Assert.ThrowsAsync<DomainException>(() => service.SubmitAsync(input));
        Assert.Contains("bekleyen", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static (ApprovalsDbContext Db, MutableTenantContext Tenant, StubCurrentUserService User) CreateFixture()
    {
        var tenant = new MutableTenantContext();
        tenant.SetTenant(Guid.NewGuid());
        tenant.SetCompany(Guid.NewGuid());
        tenant.SetBranch(Guid.NewGuid());

        var options = new DbContextOptionsBuilder<ApprovalsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        var db = new ApprovalsDbContext(options, tenant);
        var user = new StubCurrentUserService(Guid.NewGuid());
        return (db, tenant, user);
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
