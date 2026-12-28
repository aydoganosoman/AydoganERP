using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using Finance.Application.Abstractions;
using Finance.Application.Common;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.CustomerLedger.Common;
using Finance.Domain.Entities;
using Finance.Domain.Enums;
using Finance.Domain.ValueObjects;
using TenantManagement.Contracts;

namespace Finance.Application.Features.CheckNotes.Commands.CreateCheckNotesBatch;

public sealed class CreateCheckNotesBatchCommandHandler(
    IFinanceDbContext db,
    ITenantContext context,
    ICurrentUserService user,
    IBranchDirectory branches) : ICommandHandler<CreateCheckNotesBatchCommand, IReadOnlyList<CheckNoteDto>>
{
    public async Task<IReadOnlyList<CheckNoteDto>> Handle(
        CreateCheckNotesBatchCommand request,
        CancellationToken cancellationToken)
    {
        var branchId = await BranchScopeResolver.ResolveRequiredBranchAsync(
            context, user, branches, request.BranchId, cancellationToken);

        var kindLabel = request.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var created = new List<CheckNote>(request.Items.Count);

        foreach (var item in request.Items)
        {
            var money = MoneyAmount.Create(item.Amount, request.Currency, request.ExchangeRate);

            var (note, history) = request.Direction == CheckNoteDirection.Received
                ? CheckNote.CreateReceived(
                    request.Kind,
                    item.DocumentNumber,
                    request.CustomerId,
                    request.IssueDate,
                    item.DueDate,
                    money,
                    item.PortfolioNumber,
                    request.BankCode,
                    request.BankName,
                    request.BranchName,
                    request.DrawerName,
                    item.Notes)
                : CheckNote.CreateIssued(
                    request.Kind,
                    item.DocumentNumber,
                    request.CustomerId,
                    request.IssueDate,
                    item.DueDate,
                    money,
                    item.PortfolioNumber,
                    request.BankCode,
                    request.BankName,
                    request.BranchName,
                    request.DrawerName,
                    item.Notes);

            note.BranchId = branchId;
            db.CheckNotes.Add(note);
            db.CheckNoteHistories.Add(history);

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
            created.Add(note);
        }

        await db.SaveChangesAsync(cancellationToken);

        return created.Select(CheckNoteDto.From).ToList();
    }
}
