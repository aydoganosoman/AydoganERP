using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;

namespace Finance.Application.Features.CheckNotes.Commands.CancelCheckNote;

public sealed record CancelCheckNoteCommand(
    Guid CheckNoteId,
    DateTime EventDate,
    string? Notes = null) : ICommand<CheckNoteDto>, IFinanceRequest;
