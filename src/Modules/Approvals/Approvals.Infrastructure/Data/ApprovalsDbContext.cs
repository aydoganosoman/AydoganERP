using System.Data.Common;
using Approvals.Application.Abstractions;
using Approvals.Domain.Entities;
using BuildingBlocks.Domain.Interfaces;
using BuildingBlocks.Infrastructure.Data;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Approvals.Infrastructure.Data;

public class ApprovalsDbContext : TenantDbContext, IApprovalsDbContext, IOutboxDbContext, IInboxDbContext
{
    public const string Schema = "approvals";

    public DbSet<ApprovalPolicy> ApprovalPolicies => Set<ApprovalPolicy>();
    public DbSet<ApprovalPolicyStep> ApprovalPolicySteps => Set<ApprovalPolicyStep>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
    public DbSet<ApprovalDecision> ApprovalDecisions => Set<ApprovalDecision>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbTransaction? CurrentDbTransaction => Database.CurrentTransaction?.GetDbTransaction();

    public ApprovalsDbContext(DbContextOptions<ApprovalsDbContext> options, ITenantContext tenantContext)
        : base(options, tenantContext)
    {
    }

    public void AddOutboxEvent(object integrationEvent) =>
        OutboxMessages.Add(OutboxMessage.Create(integrationEvent));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ConfigureOutbox(Schema);
        modelBuilder.ConfigureInbox(Schema);

        modelBuilder.Entity<ApprovalPolicy>(entity =>
        {
            entity.ToTable("approval_policies", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(ApprovalPolicy.NameMaxLength).IsRequired();
            entity.Property(e => e.DocumentType).IsRequired();
            entity.Property(e => e.MinAmount).HasPrecision(18, 2);
            entity.Property(e => e.MaxAmount).HasPrecision(18, 2);
            entity.Property(e => e.Currency).HasMaxLength(3);
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.Priority).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.CompanyId, e.DocumentType, e.IsActive, e.Priority });
            entity.HasMany(e => e.Steps)
                .WithOne()
                .HasForeignKey(s => s.PolicyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApprovalPolicyStep>(entity =>
        {
            entity.ToTable("approval_policy_steps", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.PolicyId).IsRequired();
            entity.Property(e => e.StepOrder).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(ApprovalPolicyStep.NameMaxLength).IsRequired();
            entity.Property(e => e.ApproverRoleName).HasMaxLength(ApprovalPolicyStep.ApproverRoleNameMaxLength);
            entity.Property(e => e.RequireAll).IsRequired();
            entity.HasIndex(e => new { e.PolicyId, e.StepOrder }).IsUnique();
        });

        modelBuilder.Entity<ApprovalRequest>(entity =>
        {
            entity.ToTable("approval_requests", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.DocumentType).IsRequired();
            entity.Property(e => e.DocumentId).IsRequired();
            entity.Property(e => e.DocumentNumber).HasMaxLength(ApprovalRequest.DocumentNumberMaxLength).IsRequired();
            entity.Property(e => e.DocumentSummary).HasMaxLength(ApprovalRequest.DocumentSummaryMaxLength).IsRequired();
            entity.Property(e => e.Amount).HasPrecision(18, 2).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.RequestedByUserId).IsRequired();
            entity.Property(e => e.RequestedAtUtc).IsRequired();
            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.CurrentStepOrder).IsRequired();
            entity.Property(e => e.TotalSteps).IsRequired();
            entity.Property(e => e.RejectionReason).HasMaxLength(ApprovalRequest.RejectionReasonMaxLength);
            entity.HasIndex(e => new { e.CompanyId, e.DocumentType, e.DocumentId })
                .IsUnique()
                .HasFilter("\"Status\" = 0");
            entity.HasIndex(e => new { e.CompanyId, e.Status, e.RequestedAtUtc });
            entity.HasMany(e => e.Decisions)
                .WithOne()
                .HasForeignKey(d => d.RequestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ApprovalDecision>(entity =>
        {
            entity.ToTable("approval_decisions", Schema);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.RequestId).IsRequired();
            entity.Property(e => e.StepOrder).IsRequired();
            entity.Property(e => e.Action).IsRequired();
            entity.Property(e => e.ActorUserId).IsRequired();
            entity.Property(e => e.Comment).HasMaxLength(ApprovalDecision.CommentMaxLength);
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.HasIndex(e => new { e.RequestId, e.CreatedAtUtc });
        });

        modelBuilder.ApplyApprovalsDatabaseComments();
        modelBuilder.ApplyCommonColumnComments();
    }
}
