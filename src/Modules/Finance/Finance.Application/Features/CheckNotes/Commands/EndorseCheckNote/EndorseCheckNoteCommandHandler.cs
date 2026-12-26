using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.EndorseCheckNote;

public sealed class EndorseCheckNoteCommandHandler : ICommandHandler<EndorseCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public EndorseCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(EndorseCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var history = note.Endorse(request.TargetCustomerId, request.EventDate, request.Notes);
        _db.CheckNoteHistories.Add(history);

        var money = MoneyAmount.Create(note.Amount, note.Currency, note.ExchangeRate);
        var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var ledgerEntry = CustomerLedgerEntry.Create(
            request.TargetCustomerId,
            request.EventDate,
            LedgerDirection.Debit,
            money,
            LedgerSourceType.CheckEndorsed,
            note.Id,
            note.DocumentNumber,
            request.Notes ?? $"{kindLabel} ciro ({note.DocumentNumber})");

        ledgerEntry.BranchId = note.BranchId;
        await CustomerLedgerPoster.PostEntryAsync(_db, ledgerEntry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
