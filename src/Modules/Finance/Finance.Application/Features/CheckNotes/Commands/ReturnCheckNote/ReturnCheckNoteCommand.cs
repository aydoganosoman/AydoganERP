using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;

namespace Finance.Application.Features.CheckNotes.Commands.ReturnCheckNote;

public sealed record ReturnCheckNoteCommand(
    Guid CheckNoteId,
    DateTime EventDate,
    string? Notes = null) : ICommand<CheckNoteDto>, IFinanceRequest;
