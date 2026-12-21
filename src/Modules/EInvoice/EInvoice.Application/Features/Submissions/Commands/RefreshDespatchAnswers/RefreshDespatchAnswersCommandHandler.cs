using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Commands.RefreshDespatchAnswers;

public class RefreshDespatchAnswersCommandHandler : ICommandHandler<RefreshDespatchAnswersCommand, DespatchAnswersDto>
{
    private readonly DespatchAnswerService _service;

    public RefreshDespatchAnswersCommandHandler(DespatchAnswerService service) => _service = service;

    public Task<DespatchAnswersDto> Handle(RefreshDespatchAnswersCommand request, CancellationToken cancellationToken) =>
        _service.RefreshAsync(request.DespatchId, cancellationToken);
}
