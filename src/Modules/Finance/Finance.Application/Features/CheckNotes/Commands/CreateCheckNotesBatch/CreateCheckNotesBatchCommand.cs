using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;

public sealed record CreateCheckNotesBatchCommand(
    CheckNoteKind Kind,
    CheckNoteDirection Direction,
    Guid CustomerId,
    DateTime IssueDate,
    IReadOnlyList<CreateCheckNotesBatchItem> Items,
    string Currency = CurrencyCodes.Default,
    decimal ExchangeRate = 1m,
    string? BankCode = null,
    string? BankName = null,
    string? BranchName = null,
    string? DrawerName = null,
    Guid? BranchId = null) : ICommand<IReadOnlyList<CheckNoteDto>>, IFinanceRequest;
