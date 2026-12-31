using BuildingBlocks.Application.Messaging;
using Orders.Application.Abstractions;
using Orders.Application.Features.Quotes.Dtos;
using Orders.Contracts.Enums;

namespace Orders.Application.Features.Quotes.Commands.CreateQuote;

public sealed record CreateQuoteCommand(
    string DocumentNumber,
    OrderDirection Direction,
    DateTime QuoteDate,
    DateTime? ValidUntil,
    Guid? CustomerId,
    string? ProspectName,
    string? ProspectTaxNumber,
    string? ProspectPhone,
    string? ProspectEmail,
    string? ProspectAddress,
    string Currency,
    decimal ExchangeRate,
    string? Notes,
    IReadOnlyList<QuoteLineInput> Lines) : ICommand<QuoteDetailDto>, IOrdersRequest;
