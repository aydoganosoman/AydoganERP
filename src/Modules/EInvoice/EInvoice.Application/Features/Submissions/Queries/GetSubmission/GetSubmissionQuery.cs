using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Queries.GetSubmission;

/// <summary>The document's submission, or null while it has not been sent.</summary>
public record GetSubmissionQuery(Guid InvoiceId) : IQuery<SubmissionDto?>, IEInvoiceRequest;
