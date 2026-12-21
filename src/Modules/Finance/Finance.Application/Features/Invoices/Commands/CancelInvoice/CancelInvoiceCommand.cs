using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;

namespace Finance.Application.Features.Invoices.Commands.CancelInvoice;

public record CancelInvoiceCommand(Guid Id) : ICommand<bool>, IFinanceRequest;
