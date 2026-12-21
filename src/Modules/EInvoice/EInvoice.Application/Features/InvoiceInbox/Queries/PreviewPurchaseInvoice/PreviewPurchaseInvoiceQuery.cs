using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.InvoiceInbox.Dtos;

namespace EInvoice.Application.Features.InvoiceInbox.Queries.PreviewPurchaseInvoice;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record PreviewPurchaseInvoiceQuery(Guid Id) : IQuery<PurchasePreview>;
