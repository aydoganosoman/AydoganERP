using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Application.Features.Transactions.Common;
using Finance.Domain.Entities;
using Finance.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Commands.PayCheckNote;

public sealed class PayCheckNoteCommandHandler : ICommandHandler<PayCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public PayCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(PayCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var money = MoneyAmount.Create(note.Amount, note.Currency, note.ExchangeRate);
        var channel = note.Kind == CheckNoteKind.Check ? PaymentChannel.Check : PaymentChannel.PromissoryNote;
        var kindLabel = note.Kind == CheckNoteKind.Check ? "Çek" : "Senet";
        var tx = FinancialTransaction.CreateCheckSettlement(
            isCollection: false,
            request.BankAccountId,
            note.CustomerId,
            request.EventDate,
            channel,
            money,
            note.DocumentNumber,
            request.Notes ?? $"{kindLabel} ödemesi ({note.DocumentNumber})");
        tx.BranchId = note.BranchId;

        var history = note.MarkPaid(request.BankAccountId, tx.Id, request.EventDate, request.Notes);
        await TransactionPostingService.PostAccountOnlyAsync(_db, tx, AccountMovementDirection.Out, money, cancellationToken);
        _db.CheckNoteHistories.Add(history);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
