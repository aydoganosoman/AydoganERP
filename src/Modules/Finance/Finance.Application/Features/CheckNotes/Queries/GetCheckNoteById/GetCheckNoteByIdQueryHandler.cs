using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Finance.Application.Features.CheckNotes.Queries.GetCheckNoteById;

public sealed class GetCheckNoteByIdQueryHandler : IQueryHandler<GetCheckNoteByIdQuery, CheckNoteDetailDto>
{
    private readonly IFinanceDbContext _db;

    public GetCheckNoteByIdQueryHandler(IFinanceDbContext db)
    {
        _db = db;
    }

    public async Task<CheckNoteDetailDto> Handle(GetCheckNoteByIdQuery request, CancellationToken cancellationToken)
    {
        var note = await _db.CheckNotes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(CheckNote), request.Id);

        var history = await _db.CheckNoteHistories
            .AsNoTracking()
            .Where(h => h.CheckNoteId == note.Id)
            .OrderBy(h => h.EventDate)
            .ThenBy(h => h.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return CheckNoteDetailDto.From(note, history);
    }
}
