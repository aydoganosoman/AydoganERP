using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;

namespace Finance.Application.Features.CheckNotes.Queries.GetCheckNoteById;

public sealed record GetCheckNoteByIdQuery(Guid Id) : IQuery<CheckNoteDetailDto>, IFinanceRequest;
