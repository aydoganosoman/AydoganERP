using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Features.Submissions.Dtos;

namespace EInvoice.Application.Features.Submissions.Queries.GetDespatchAnswers;

public record GetDespatchAnswersQuery(Guid DespatchId) : IQuery<DespatchAnswersDto>;
