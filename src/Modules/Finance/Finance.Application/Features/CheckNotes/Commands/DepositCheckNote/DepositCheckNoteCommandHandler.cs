using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CheckNotes.Commands.DepositCheckNote;

public sealed class DepositCheckNoteCommandHandler : ICommandHandler<DepositCheckNoteCommand, CheckNoteDto>
{
    private readonly IFinanceDbContext _db;

    public DepositCheckNoteCommandHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDto> Handle(DepositCheckNoteCommand request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .FirstOrDefaultAsync(c => c.Id == request.CheckNoteId, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.CheckNoteId);

        var account = await _db.FinancialAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.BankAccountId, cancellationToken)
            ?? throw new NotFoundException(nameof(FinancialAccount), request.BankAccountId);

        Guard.Against(!account.IsActive, $"'{account.Name}' hesabı pasif durumdadır.");
        Guard.Against(
            !string.Equals(account.Currency, note.Currency, StringComparison.OrdinalIgnoreCase),
            $"'{account.Name}' hesabı {account.Currency} para birimindedir; {note.Currency} çek/senet tahsile verilemez.");

        var history = note.DepositToBank(account.Id, request.EventDate, request.Notes);
        _db.CheckNoteHistories.Add(history);
        await _db.SaveChangesAsync(cancellationToken);

        return CheckNoteDto.From(note);
    }
}
