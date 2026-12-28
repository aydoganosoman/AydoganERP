using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Common.Helpers;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Inventory.Contracts;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

namespace Finance.Application.Features.CommercialReceipts.Commands.UpdateCommercialReceipt;

public sealed class UpdateCommercialReceiptCommandHandler
    : ICommandHandler<UpdateCommercialReceiptCommand, CommercialReceiptDto>
{
    private readonly IFinanceDbContext _db;
    private readonly IWarehouseDirectory? _warehouses;
    private readonly IClassificationDirectory? _classifications;

    public UpdateCommercialReceiptCommandHandler(
        IFinanceDbContext db,
        IEnumerable<IWarehouseDirectory> warehouses,
        IEnumerable<IClassificationDirectory> classifications)
    {
        _db = db;
        _warehouses = warehouses.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
    }

    public async Task<CommercialReceiptDto> Handle(UpdateCommercialReceiptCommand request, CancellationToken cancellationToken)
    {
        var receipt = await _db.CommercialReceipts
            .Include(r => r.Lines)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CommercialReceipt), request.Id);

        var lines = request.Lines ?? [];
        await DocumentWarehouses.EnsureKnownActiveAsync(
            _warehouses, request.WarehouseId, lines.Select(l => l.WarehouseId), cancellationToken);
        await Classifications.EnsureKnownAsync(
            _classifications, request.CategoryId, request.FolderId, request.TagIds, cancellationToken);

        receipt.UpdateHeader(new CommercialReceiptHeader(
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
                .AnyAsync(r => r.Id != receipt.Id && r.ReceiptNumber == receipt.ReceiptNumber, cancellationToken);
            Guard.Against(duplicate, $"'{receipt.ReceiptNumber}' numaralı fiş zaten mevcut.");
        }

        if (request.Lines is not null)
        {
            receipt.ReplaceLines(lines.Select(l => l.ToDomain()));
        }

        if (request.CategoryId.HasValue || request.FolderId.HasValue || request.TagIds is not null)
        {
            receipt.Classify(new DocumentClassification(request.CategoryId, request.FolderId, request.TagIds));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return CommercialReceiptDto.From(receipt);
    }
}
