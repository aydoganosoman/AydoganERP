using Finance.Domain.Entities;

namespace Finance.Application.Features.CheckNotes.Dtos;

public sealed record CheckNoteDetailDto(
    CheckNoteDto CheckNote,
    IReadOnlyList<CheckNoteHistoryDto> History)
{
    public static CheckNoteDetailDto From(CheckNote note, IEnumerable<CheckNoteHistory> history) =>
        new(
            CheckNoteDto.From(note),
            history.OrderBy(h => h.EventDate).ThenBy(h => h.CreatedAtUtc).Select(CheckNoteHistoryDto.From).ToList());
}
