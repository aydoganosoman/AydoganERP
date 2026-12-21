using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.RetrySubmission;

/// <summary>Sends a failed document again, once its problem is fixed.</summary>
public record RetrySubmissionCommand(Guid InvoiceId) : ICommand<SubmissionDto>, IEInvoiceRequest;
