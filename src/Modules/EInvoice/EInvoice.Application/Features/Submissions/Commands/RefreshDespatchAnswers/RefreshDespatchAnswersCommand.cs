using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Commands.RefreshDespatchAnswers;

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record RefreshDespatchAnswersCommand(Guid DespatchId) : ICommand<DespatchAnswersDto>;
