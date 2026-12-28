using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.CommercialReceipts.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using TenantManagement.Contracts;

namespace Finance.Application.Features.CommercialReceipts.Commands.CreateCommercialReceipt;

public sealed class CreateCommercialReceiptCommandHandler
    : ICommandHandler<CreateCommercialReceiptCommand, CommercialReceiptDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IWarehouseDirectory? _warehouses;
    private readonly IClassificationDirectory? _classifications;
    private readonly TimeProvider _time;
    private readonly ITenantContext _context;
    private readonly ICurrentUserService _user;
    private readonly IBranchDirectory _branches;

    public CreateCommercialReceiptCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IWarehouseDirectory> warehouses,
        IEnumerable<IClassificationDirectory> classifications,
        TimeProvider time,
        ITenantContext context,
        ICurrentUserService user,
        IBranchDirectory branches)
    {
        _db = db;
        _warehouses = warehouses.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
        _time = time;
        _context = context;
        _user = user;
        _branches = branches;
    }

    public async Task<CommercialReceiptDto> Handle(CreateCommercialReceiptCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            _context, _user, _branches, request.BranchId, cancellationToken);
        var lines = request.Lines ?? [];
        await DocumentWarehouses.EnsureKnownActiveAsync(
            _warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);
        await Classifications.EnsureKnownAsync(
            _classifications, request.CategoryId, request.FolderId, request.TagIds, cancellationToken);

        var receipt = CommercialReceipt.Create(
            request.ReceiptType,
            new CommercialReceiptHeader(
                ReceiptDate: request.ReceiptDate,
                Channel: request.Channel,
                PriceMode: request.PriceMode,
                CustomerId: request.CustomerId,
                CustomerName: request.CustomerName,
                Currency: request.Currency,
                ExchangeRate: request.ExchangeRate,
                DueDate: request.DueDate,
                ExternalDocumentNumber: request.ExternalDocumentNumber,
                Notes: request.Notes,
                ReceiptDiscountRate: request.ReceiptDiscountRate,
                ReceiptDiscountAmount: request.ReceiptDiscountAmount,
                RoundingAmount: request.RoundingAmount,
                IssueTime: request.IssueTime,
                WarehouseId: request.WarehouseId,
                ReferenceReceiptId: request.ReferenceReceiptId,
                ReceiptNumber: request.ReceiptNumber));
        if (receipt.ReceiptNumber is not null)
        {
            var duplicate = await _db.CommercialReceipts.AsNoTracking()
                .AnyAsync(r => r.ReceiptNumber == receipt.ReceiptNumber, cancellationToken);
            Guard.Against(duplicate, $"'{receipt.ReceiptNumber}' numaralı fiş zaten mevcut.");
        }

        receipt.BranchId = branchId;

        if (lines.Count > 0)
        {
            receipt.ReplaceLines(lines.Select(l => l.ToDomain()));
        }

        if (request.CategoryId.HasValue || request.FolderId.HasValue || request.TagIds is { Count: > 0 })
        {
            receipt.Classify(new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds));
        }

        _db.CommercialReceipts.Add(receipt);

        if (request.PostImmediately)
        {
            await CommercialReceiptPoster.PostAsync(
                _db, receipt, request.Payments, _time.GetUtcNow().UtcDateTime, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return CommercialReceiptDto.From(receipt);
    }
}
