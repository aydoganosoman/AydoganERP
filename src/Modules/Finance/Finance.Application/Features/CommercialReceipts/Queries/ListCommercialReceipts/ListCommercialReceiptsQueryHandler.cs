using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CommercialReceipts.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CommercialReceipts.Queries.ListCommercialReceipts;

public sealed class ListCommercialReceiptsQueryHandler
    : IQueryHandler<ListCommercialReceiptsQuery, PagedResult<CommercialReceiptSummaryDto>>
{
    private readonly IFinanceDbContext _db;

    public ListCommercialReceiptsQueryHandler(IFinanceDbContext db) => _db = db;

    public async Task<PagedResult<CommercialReceiptSummaryDto>> Handle(
        ListCommercialReceiptsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var f = request.Filter;

        var query = _db.CommercialReceipts.AsNoTracking();

        if (f.ReceiptType.HasValue)
        {
            query = query.Where(r => r.ReceiptType == f.ReceiptType.Value);
        }

        if (f.Channel.HasValue)
        {
            query = query.Where(r => r.Channel == f.Channel.Value);
        }

        if (f.Status.HasValue)
        {
            query = query.Where(r => r.Status == f.Status.Value);
        }

        if (f.PaymentStatus.HasValue)
        {
            query = query.Where(r => r.PaymentStatus == f.PaymentStatus.Value);
        }

        if (f.Converted.HasValue)
        {
            query = f.Converted.Value
                ? query.Where(r => r.ConvertedInvoiceId != null)
                : query.Where(r => r.ConvertedInvoiceId == null);
        }

        if (f.CustomerId.HasValue)
        {
            query = query.Where(r => r.CustomerId == f.CustomerId.Value);
        }

        if (f.WarehouseId.HasValue)
        {
            query = query.Where(r => r.WarehouseId == f.WarehouseId.Value);
        }

        if (f.From is { } fromDate)
        {
            var fromUtc = TurkeyTime.StartOfDayUtc(fromDate);
            query = query.Where(r => r.ReceiptDate >= fromUtc);
        }

        if (f.To is { } toDate)
        {
            var toExclusiveUtc = TurkeyTime.StartOfDayUtc(toDate.AddDays(1));
            query = query.Where(r => r.ReceiptDate < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(f.Currency))
        {
            var currency = CurrencyCodes.Normalize(f.Currency);
            query = query.Where(r => r.Currency == currency);
        }

        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var pattern = "%" + f.Q.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(r =>
                EF.Functions.Like((r.ReceiptNumber ?? "").ToLower(), pattern, "\\")
                || EF.Functions.Like((r.ExternalDocumentNumber ?? "").ToLower(), pattern, "\\")
                || EF.Functions.Like((r.CustomerName ?? "").ToLower(), pattern, "\\")
                || EF.Functions.Like((r.Notes ?? "").ToLower(), pattern, "\\"));
        }

        if (f.CategoryId.HasValue)
        {
            query = query.Where(r => r.CategoryId == f.CategoryId.Value);
        }

        if (f.FolderId.HasValue)
        {
            query = query.Where(r => r.FolderId == f.FolderId.Value);
        }

        if (f.TagIds is { Count: > 0 })
        {
            var tags = f.TagIds.ToArray();
            query = query.Where(r => r.TagIds.Any(t => tags.Contains(t)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.ReceiptDate)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CommercialReceiptSummaryDto>(
            items.Select(CommercialReceiptSummaryDto.From).ToList(),
            page,
            pageSize,
            totalCount);
    }
}
