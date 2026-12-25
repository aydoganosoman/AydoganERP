using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;

namespace Finance.Application.Features.CheckNotes.Commands.CollectCheckNote;

public sealed record CollectCheckNoteCommand(
    Guid CheckNoteId,
    Guid BankAccountId,
    DateTime EventDate,
    string? Notes = null) : ICommand<CheckNoteDto>, IFinanceRequest;
