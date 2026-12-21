using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;

namespace EInvoice.Application.Features.Submissions.Queries.FindTaxpayer;

/// <summary>Whether a buyer receives e-invoices, and at which inbox aliases.</summary>
public record FindTaxpayerQuery(string TaxNumber) : IQuery<TaxpayerInfo?>;
