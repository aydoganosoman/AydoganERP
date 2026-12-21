using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.SendInvoice;

/// <summary>
/// Queues an issued e-document for its integrator. Sending happens in the background; asking twice returns
/// the same submission.
/// </summary>
public record SendInvoiceCommand(Guid InvoiceId) : ICommand<SubmissionDto>, IEInvoiceRequest;
