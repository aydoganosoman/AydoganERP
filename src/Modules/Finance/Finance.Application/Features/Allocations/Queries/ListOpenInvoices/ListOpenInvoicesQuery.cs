using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Allocations.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Allocations.Queries.ListOpenInvoices;

public sealed record ListOpenInvoicesQuery(
    Guid? CustomerId = null,
    InvoiceType? InvoiceType = null,
    string? Currency = null,
    DateOnly? AsOf = null
) : IQuery<IReadOnlyList<OpenInvoiceDto>>, IFinanceRequest;
