using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.SendDespatch;

/// <summary>Queues an issued e-despatch advice (e-irsaliye) for the company's integrator, once.</summary>
public record SendDespatchCommand(Guid DespatchId) : ICommand<SubmissionDto>, IEInvoiceRequest;
