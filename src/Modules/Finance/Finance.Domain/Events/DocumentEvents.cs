using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;

namespace Finance.Domain.Events;

public record InvoiceIssued(Invoice Invoice, bool CoveredByDespatches) : IDomainEvent;

public record InvoiceCancelled(Invoice Invoice) : IDomainEvent;

public record DespatchIssued(Despatch Despatch) : IDomainEvent;
