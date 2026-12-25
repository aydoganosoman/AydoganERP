using EInvoice.Domain;
using EInvoice.Domain.Enums;

namespace EInvoice.Application.Features.Submissions.Dtos;

public record DespatchAnswerLineDto(
    string LineId,
    string ItemName,
    string UnitCode,
    decimal ReceivedQuantity,
    decimal RejectedQuantity,
    decimal ShortQuantity,
    decimal OversupplyQuantity,
    string? RejectReason
);

public record DespatchAnswerDto(
    Guid Id,
    string? Number,
    Guid? Ettn,
    DateTime IssuedAt,
    DateTime? DeliveredAt,
    string? Note,
    DateTime FetchedAt,
    IReadOnlyList<DespatchAnswerLineDto> Lines
)
{
    public static DespatchAnswerDto From(DespatchAnswerRecord r) =>
        new(
            r.Id,
            r.Number,
            r.Ettn,
            r.IssuedAt,
            r.DeliveredAt,
            r.Note,
            r.FetchedAt,
            r.Lines.Select(l => new DespatchAnswerLineDto(
                l.LineId,
                l.ItemName,
                l.UnitCode,
                l.ReceivedQuantity,
                l.RejectedQuantity,
                l.ShortQuantity,
                l.OversupplyQuantity,
                l.RejectReason
            ))
                .ToList()
        );
}

/// <summary>
/// The receiver's answers to an outgoing e-despatch. <paramref name="CanRead"/> says whether the integrator the
/// despatch went through gives the answers at all; when it does not, only <paramref name="Status"/> is known.
/// </summary>
/// <param name="Sent">Whether the despatch has reached the integrator; nothing can be answered before.</param>
public record DespatchAnswersDto(
    Guid DespatchId,
    bool Sent,
    string? ProviderKey,
    bool CanRead,
    SubmissionStatus? Status,
    string? ProviderStatus,
    string? Message,
    IReadOnlyList<DespatchAnswerDto> Answers
);
