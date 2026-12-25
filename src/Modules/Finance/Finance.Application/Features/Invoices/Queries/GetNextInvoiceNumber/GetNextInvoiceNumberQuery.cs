using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Queries.GetNextInvoiceNumber;

/// <summary>
/// The number an outgoing invoice of this type would take from the series if issued now, for the form to show.
/// Nothing is taken: an invoice issued in between takes it first.
/// </summary>
public record GetNextInvoiceNumberQuery(
    InvoiceType InvoiceType,
    EDocumentType DocumentType,
    Guid? SeriesId = null,
    DateTime? InvoiceDate = null) : IQuery<NextInvoiceNumberDto>, IFinanceRequest;
