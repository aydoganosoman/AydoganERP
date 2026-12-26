using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNote;

public sealed record CreateCheckNoteCommand(
    CheckNoteKind Kind,
    CheckNoteDirection Direction,
    string DocumentNumber,
    Guid CustomerId,
    DateTime IssueDate,
    DateTime DueDate,
    decimal Amount,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1m,
    string? PortfolioNumber = null,
    string? BankCode = null,
    string? BankName = null,
    string? BranchName = null,
    string? DrawerName = null,
    string? Notes = null,
    Guid? BranchId = null) : ICommand<CheckNoteDto>, IFinanceRequest;
