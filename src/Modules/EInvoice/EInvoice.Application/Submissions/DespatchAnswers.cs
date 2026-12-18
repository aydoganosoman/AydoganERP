using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Abstractions;
using EInvoice.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TenantManagement.Contracts;

namespace EInvoice.Application.Submissions;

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

/// <summary>Reads, keeps and shows the receipt advices receivers send for the company's despatches.</summary>
public class DespatchAnswerService
{
    private readonly IEInvoiceDbContext _db;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly ILogger<DespatchAnswerService> _logger;

    public DespatchAnswerService(
        IEInvoiceDbContext db,
        IEInvoiceCredentialStore credentials,
        IntegratorRegistry integrators,
        ITenantContext tenant,
        TimeProvider time,
        ILogger<DespatchAnswerService> logger
    )
    {
        _db = db;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
        _logger = logger;
    }

    /// <summary>What is kept here; the integrator is not asked.</summary>
    public async Task<DespatchAnswersDto> GetAsync(Guid despatchId, CancellationToken cancellationToken)
    {
        var (submission, answers) = await LoadAsync(despatchId, cancellationToken);
        return ToDto(despatchId, submission, answers);
    }

    /// <summary>Asks the integrator for the answers and keeps what it gives in place of what was kept.</summary>
    public async Task<DespatchAnswersDto> RefreshAsync(Guid despatchId, CancellationToken cancellationToken)
    {
        var (submission, kept) = await LoadAsync(despatchId, cancellationToken);
        if (submission is null || !submission.IsSent)
        {
            throw new DomainException("İrsaliye henüz entegratöre ulaşmadı; yanıtı da yok.");
        }

        if (_integrators.Find(submission.ProviderKey) is not IDespatchAnswerReader reader)
        {
            return ToDto(despatchId, submission, kept);
        }

        var account =
            await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken)
            ?? throw new DomainException("Firmanın aktif bir e-fatura hesabı yok.");
        if (!string.Equals(account.ProviderKey, submission.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("İrsaliye, firmanın şu anki entegratöründen gönderilmedi; yanıtı okunamıyor.");
        }

        IReadOnlyList<DespatchAnswer> answers;
        try
        {
            answers = await reader.GetDespatchAnswersAsync(account, submission.Ettn, cancellationToken);
        }
        catch (Exception exception)
            when (exception is not (IntegratorRejectedException or IntegratorUnavailableException)
                && !cancellationToken.IsCancellationRequested
            )
        {
            _logger.LogWarning(exception, "Reading the answers of despatch {DespatchId} failed", despatchId);
            throw new IntegratorUnavailableException("Entegratöre ulaşılamadı.", exception);
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var records = answers
            .Select(a =>
                DespatchAnswerRecord.Record(
                    despatchId,
                    a.Number,
                    a.Ettn,
                    a.IssuedAt,
                    a.DeliveredAt,
                    a.Note,
                    a.Lines.Select(l => new DespatchAnswerItem(
                        l.LineId,
                        l.ItemName,
                        l.UnitCode,
                        l.ReceivedQuantity,
                        l.RejectedQuantity,
                        l.ShortQuantity,
                        l.OversupplyQuantity,
                        l.RejectReason
                    )),
                    now
                )
            )
            .ToList();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var stale = await _db.DespatchAnswers.Where(a => a.DespatchId == despatchId).ToListAsync(cancellationToken);
        _db.DespatchAnswers.RemoveRange(stale);
        _db.DespatchAnswers.AddRange(records);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToDto(despatchId, submission, records);
    }

    private async Task<(EInvoiceSubmission? Submission, List<DespatchAnswerRecord> Answers)> LoadAsync(
        Guid despatchId,
        CancellationToken cancellationToken
    )
    {
        RequireCompany();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var submission = await _db
            .Submissions.AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.InvoiceId == despatchId && s.DocumentKind == (int)Finance.Contracts.EDocumentKind.EDespatch,
                cancellationToken
            );
        var answers = await _db
            .DespatchAnswers.AsNoTracking()
            .Where(a => a.DespatchId == despatchId)
            .OrderBy(a => a.IssuedAt)
            .ToListAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (submission, answers);
    }

    private DespatchAnswersDto ToDto(Guid despatchId, EInvoiceSubmission? submission, IReadOnlyList<DespatchAnswerRecord> answers)
    {
        if (submission is null)
        {
            return new DespatchAnswersDto(
                despatchId,
                false,
                null,
                false,
                null,
                null,
                "İrsaliye e-irsaliye olarak gönderilmedi.",
                []
            );
        }

        var canRead = _integrators.Find(submission.ProviderKey) is IDespatchAnswerReader;
        var message = !submission.IsSent
            ? "İrsaliye henüz entegratöre ulaşmadı."
            : !canRead
                ? "Bu entegratör, alıcının gönderdiği irsaliye yanıtını kalem bazında vermiyor; yalnızca durumu görülebilir."
                : answers.Count == 0
                    ? "Alıcının yanıtı henüz gelmedi."
                    : null;
        return new DespatchAnswersDto(
            despatchId,
            submission.IsSent,
            submission.ProviderKey,
            canRead,
            submission.Status,
            submission.ProviderStatus,
            message,
            answers.Select(DespatchAnswerDto.From).ToList()
        );
    }

    private Guid RequireTenant() => _tenant.TenantId ?? throw new ForbiddenAccessException();

    private Guid RequireCompany() => _tenant.CompanyId ?? throw new ForbiddenAccessException();
}

public record GetDespatchAnswersQuery(Guid DespatchId) : IRequest<DespatchAnswersDto>;

public class GetDespatchAnswersHandler : IRequestHandler<GetDespatchAnswersQuery, DespatchAnswersDto>
{
    private readonly DespatchAnswerService _service;

    public GetDespatchAnswersHandler(DespatchAnswerService service) => _service = service;

    public Task<DespatchAnswersDto> Handle(GetDespatchAnswersQuery request, CancellationToken cancellationToken) =>
        _service.GetAsync(request.DespatchId, cancellationToken);
}

/// <summary>Calls the integrator, so it holds no database transaction while it waits.</summary>
public record RefreshDespatchAnswersCommand(Guid DespatchId) : IRequest<DespatchAnswersDto>;

public class RefreshDespatchAnswersHandler : IRequestHandler<RefreshDespatchAnswersCommand, DespatchAnswersDto>
{
    private readonly DespatchAnswerService _service;

    public RefreshDespatchAnswersHandler(DespatchAnswerService service) => _service = service;

    public Task<DespatchAnswersDto> Handle(RefreshDespatchAnswersCommand request, CancellationToken cancellationToken) =>
        _service.RefreshAsync(request.DespatchId, cancellationToken);
}
