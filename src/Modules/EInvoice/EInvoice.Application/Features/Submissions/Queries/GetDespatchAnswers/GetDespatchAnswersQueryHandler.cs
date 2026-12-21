using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Services;

namespace EInvoice.Application.Features.Submissions.Queries.GetDespatchAnswers;

public class GetDespatchAnswersQueryHandler : IQueryHandler<GetDespatchAnswersQuery, DespatchAnswersDto>
{
    private readonly DespatchAnswerService _service;

    public GetDespatchAnswersQueryHandler(DespatchAnswerService service) => _service = service;

    public Task<DespatchAnswersDto> Handle(GetDespatchAnswersQuery request, CancellationToken cancellationToken) =>
        _service.GetAsync(request.DespatchId, cancellationToken);
}
