using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNote;

public sealed class CreateCheckNoteCommandHandler : ICommandHandler<CreateCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public CreateCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(CreateCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var money = MoneyAmount.Create(request.Amount, request.Currency, request.ExchangeRate);

        var (note, history) = request.Direction == CheckNoteDirection.Received
            ? CheckNote.CreateReceived(
                request.Kind,
                request.DocumentNumber,
                request.CustomerId,
                request.IssueDate,
                request.DueDate,
                money,
                request.PortfolioNumber,
                request.BankCode,
                request.BankName,
                request.BranchName,
                request.DrawerName,
                request.Notes)
            : CheckNote.CreateIssued(
                request.Kind,
                request.DocumentNumber,
                request.CustomerId,
                request.IssueDate,
                request.DueDate,
                money,
                request.PortfolioNumber,
                request.BankCode,
                request.BankName,
                request.BranchName,
                request.DrawerName,
                request.Notes);

        _db.CheckNotes.Add(note);
        _db.CheckNoteHistories.Add(history);

        var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var ledgerEntry = note.Direction == CheckNoteDirection.Received
            ? CustomerLedgerEntry.Create(
                note.CustomerId,
                note.IssueDate,
                LedgerDirection.Credit,
                money,
                LedgerSourceType.CheckReceived,
                note.Id,
                note.DocumentNumber,
                $"Alınan {kindLabel} ({note.DocumentNumber})")
            : CustomerLedgerEntry.Create(
                note.CustomerId,
                note.IssueDate,
                LedgerDirection.Debit,
                money,
                LedgerSourceType.CheckIssued,
                note.Id,
                note.DocumentNumber,
                $"Verilen {kindLabel} ({note.DocumentNumber})");

        await CustomerLedgerPoster.PostEntryAsync(_db, ledgerEntry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
