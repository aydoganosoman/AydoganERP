using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.CancelCheckNote;

public sealed class CancelCheckNoteCommandHandler : ICommandHandler<CancelCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public CancelCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(CancelCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var history = note.Cancel(request.EventDate, request.Notes);
        _db.CheckNoteHistories.Add(history);

        var money = MoneyAmount.Create(note.Amount, note.Currency, note.ExchangeRate);
        var oppositeDirection = note.Direction == CheckNoteDirection.Received
            ? LedgerDirection.Debit
            : LedgerDirection.Credit;
        var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var ledgerEntry = CustomerLedgerEntry.Create(
            note.CustomerId,
            request.EventDate,
            oppositeDirection,
            money,
            LedgerSourceType.CheckCancelled,
            note.Id,
            note.DocumentNumber,
            request.Notes ?? $"{kindLabel} iptali ({note.DocumentNumber})");

        ledgerEntry.BranchId = note.BranchId;
        await CustomerLedgerPoster.PostEntryAsync(_db, ledgerEntry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
