using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Finance.Domain.Enums;
using TenantManagement.Contracts;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNote;

public sealed class CreateCheckNoteCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches) : ICommandHandler<CreateCheckNoteCommand, CheckNoteDto>
{
    public async Task<CheckNoteDto> Handle(CreateCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            context, user, branches, request.BranchId, cancellationToken);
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
        note.BranchId = branchId;

        db.CheckNotes.Add(note);
        db.CheckNoteHistories.Add(history);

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

        ledgerEntry.BranchId = note.BranchId;
        await CustomerLedgerPoster.PostEntryAsync(db, ledgerEntry, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
