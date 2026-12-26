using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;

namespace Finance.Domain.Events;

public record InvoiceIssued(Invoice Invoice, bool CoveredByDespatches) : IDomainEvent;

public record InvoiceCancelled(Invoice Invoice) : IDomainEvent;

public record DespatchIssued(Despatch Despatch) : IDomainEvent;

public record FinancialTransactionPosted(FinancialTransaction Transaction) : IDomainEvent;

public record FinancialTransactionReversed(FinancialTransaction Original, FinancialTransaction Reversal) : IDomainEvent;

public record CommercialReceiptPosted(CommercialReceipt Receipt) : IDomainEvent;

public record CommercialReceiptCancelled(CommercialReceipt Receipt) : IDomainEvent;
