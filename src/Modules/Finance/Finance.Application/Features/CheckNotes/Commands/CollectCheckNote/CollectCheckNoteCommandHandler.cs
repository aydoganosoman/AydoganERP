using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.Transactions.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.CollectCheckNote;

public sealed class CollectCheckNoteCommandHandler : ICommandHandler<CollectCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public CollectCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(CollectCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var money = MoneyAmount.Create(note.Amount, note.Currency, note.ExchangeRate);
        var channel = note.Kind == CheckNoteKind.Check ? PaymentChannel.Check : PaymentChannel.PromissoryNote;
        var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var tx = FinancialTransaction.CreateCheckSettlement(
            isCollection: true,
            request.BankAccountId,
            note.CustomerId,
            request.EventDate,
            channel,
            money,
            note.DocumentNumber,
            request.Notes ?? $"{kindLabel} tahsilatı ({note.DocumentNumber})");
        tx.BranchId = note.BranchId;

        var history = note.MarkCollected(request.BankAccountId, tx.Id, request.EventDate, request.Notes);
        await TransactionPostingService.PostAccountOnlyAsync(_db, tx, AccountMovementDirection.In, money, cancellationToken);
        _db.CheckNoteHistories.Add(history);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
