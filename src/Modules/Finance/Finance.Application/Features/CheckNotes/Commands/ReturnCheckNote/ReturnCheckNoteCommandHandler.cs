using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.ReturnCheckNote;

public sealed class ReturnCheckNoteCommandHandler : ICommandHandler<ReturnCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public ReturnCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(ReturnCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var wasInPortfolio = note.Status == CheckNoteStatus.InPortfolio;
        var history = note.MarkReturned(request.EventDate, request.Notes);
        _db.CheckNoteHistories.Add(history);

        // Returning directly from portfolio restores customer debt; bounced checks already restored it on bounce.
        if (wasInPortfolio)
        {
            var money = MoneyAmount.Create(note.Amount, note.Currency, note.ExchangeRate);
            var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
            var ledgerEntry = CustomerLedgerEntry.Create(
                note.CustomerId,
                request.EventDate,
                LedgerDirection.Debit,
                money,
                LedgerSourceType.CheckCancelled,
                note.Id,
                note.DocumentNumber,
                request.Notes ?? $"{kindLabel} iadesi ({note.DocumentNumber})");
            ledgerEntry.BranchId = note.BranchId;
            await CustomerLedgerPoster.PostEntryAsync(_db, ledgerEntry, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return CheckNoteDto.From(note);
    }
}
