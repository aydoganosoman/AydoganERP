using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Queries.GetSubmissions;

/// <summary>The submissions of the given documents; documents never sent are left out.</summary>
public record GetSubmissionsQuery(IReadOnlyCollection<Guid> DocumentIds) : IQuery<IReadOnlyList<SubmissionDto>>, IEInvoiceRequest;
