using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Despatches.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Despatches.Queries.ListDespatches;

/// <param name="From">First despatch day in Turkey's calendar; <paramref name="To"/> is the last, included.</param>
/// <param name="Invoiced">True for despatches billed on an invoice, false for those not yet billed.</param>
/// <param name="TagIds">Despatches carrying any of these tags.</param>
public record ListDespatchesQuery(int Page = 1, int PageSize = 20, DespatchStatus? Status = null, string? Search = null,
    DateOnly? From = null, DateOnly? To = null, bool? Invoiced = null, Guid? CategoryId = null, Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null)
    : IQuery<PagedResult<DespatchSummaryDto>>, IFinanceRequest;
