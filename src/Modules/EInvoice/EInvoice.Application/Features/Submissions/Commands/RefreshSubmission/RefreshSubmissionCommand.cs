using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.RefreshSubmission;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record RefreshSubmissionCommand(Guid InvoiceId) : ICommand<SubmissionDto>;
