using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.CheckNotes.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CheckNotes.Queries.ListCheckNotes;

public sealed record ListCheckNotesQuery(
    CheckNoteKind? Kind = null,
    CheckNoteDirection? Direction = null,
    CheckNoteStatus? Status = null,
    Guid? CustomerId = null,
    string? Currency = null,
    DateOnly? DueFrom = null,
    DateOnly? DueTo = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 20,
    Guid? BranchId = null,
    string? BankCode = null,
    Guid? BankAccountId = null
) : IQuery<PagedResult<CheckNoteDto>>, IFinanceRequest;
