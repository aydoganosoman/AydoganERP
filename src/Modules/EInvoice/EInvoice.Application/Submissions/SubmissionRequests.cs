using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Abstractions;
using EInvoice.Domain;
using Finance.Contracts;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Submissions;

/// <summary>
/// Queues an issued e-document for its integrator. Sending happens in the background; asking twice returns
/// the same submission.
/// </summary>
public record SendInvoiceCommand(Guid InvoiceId) : IRequest<SubmissionDto>, IEInvoiceRequest;

public class SendInvoiceHandler : IRequestHandler<SendInvoiceCommand, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly IInvoiceDocumentReader _documents;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly ITenantDirectory? _directory;

    public SendInvoiceHandler(IEInvoiceDbContext db, IInvoiceDocumentReader documents, IEInvoiceCredentialStore credentials,
        IntegratorRegistry integrators, ITenantContext tenant, TimeProvider time, ITenantDirectory? directory = null)
    {
        _db = db;
        _documents = documents;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
        _directory = directory;
    }

    public async Task<SubmissionDto> Handle(SendInvoiceCommand request, CancellationToken cancellationToken)
    {
        var existing = await _db.Submissions.FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken);
        if (existing is not null)
        {
            return SubmissionDto.From(existing);
        }

        var document = await _documents.GetIssuedEDocumentAsync(request.InvoiceId, cancellationToken)
            ?? throw Invalid("Yalnızca düzenlenmiş giden bir e-fatura ya da e-arşiv fatura gönderilebilir.");

        var account = await _credentials.GetActiveAsync(_tenant.TenantId!.Value, _tenant.CompanyId!.Value, cancellationToken)
            ?? throw Invalid("Firmanın aktif bir e-fatura hesabı yok.");

        if (_integrators.Find(account.ProviderKey) is null)
        {
            throw Invalid($"'{account.ProviderKey}' entegratörü henüz desteklenmiyor.");
        }

        var now = _time.GetUtcNow().UtcDateTime;
        if (_directory is not null)
        {
            var monthlyLimit = await _directory.GetMonthlyEInvoiceLimitAsync(_tenant.TenantId!.Value, cancellationToken);
            if (monthlyLimit.HasValue)
            {
                var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var sentThisMonth = await _db.Submissions.AsNoTracking()
                    .CountAsync(s => s.QueuedAt >= monthStart, cancellationToken);
                if (sentThisMonth >= monthlyLimit.Value)
                {
                    throw Invalid($"Bu ay için e-belge gönderim kotanız ({monthlyLimit.Value} belge) dolmuştur.");
                }
            }
        }

        var awaitsAnswer = document is { DocumentKind: EDocumentKind.EInvoice, Scenario: DocumentScenario.Commercial };
        var submission = EInvoiceSubmission.Create(document.InvoiceId, account.ProviderKey, document.Ettn,
            document.DocumentNumber, (int)document.DocumentKind, awaitsAnswer, now);

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }

    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure(nameof(SendInvoiceCommand.InvoiceId), message) });
}

/// <summary>Queues an issued e-despatch advice (e-irsaliye) for the company's integrator, once.</summary>
public record SendDespatchCommand(Guid DespatchId) : IRequest<SubmissionDto>, IEInvoiceRequest;

public class SendDespatchHandler : IRequestHandler<SendDespatchCommand, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly IDespatchDocumentReader _despatches;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly ITenantDirectory? _directory;

    public SendDespatchHandler(IEInvoiceDbContext db, IDespatchDocumentReader despatches, IEInvoiceCredentialStore credentials,
        IntegratorRegistry integrators, ITenantContext tenant, TimeProvider time, ITenantDirectory? directory = null)
    {
        _db = db;
        _despatches = despatches;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
        _directory = directory;
    }

    public async Task<SubmissionDto> Handle(SendDespatchCommand request, CancellationToken cancellationToken)
    {
        var existing = await _db.Submissions.FirstOrDefaultAsync(s => s.InvoiceId == request.DespatchId, cancellationToken);
        if (existing is not null)
        {
            return SubmissionDto.From(existing);
        }

        var document = await _despatches.GetIssuedAsync(request.DespatchId, cancellationToken)
            ?? throw Invalid("Yalnızca düzenlenmiş bir irsaliye gönderilebilir.");

        var account = await _credentials.GetActiveAsync(_tenant.TenantId!.Value, _tenant.CompanyId!.Value, cancellationToken)
            ?? throw Invalid("Firmanın aktif bir e-fatura hesabı yok.");

        if (_integrators.Find(account.ProviderKey) is null)
        {
            throw Invalid($"'{account.ProviderKey}' entegratörü henüz desteklenmiyor.");
        }

        var now = _time.GetUtcNow().UtcDateTime;
        if (_directory is not null)
        {
            var monthlyLimit = await _directory.GetMonthlyEInvoiceLimitAsync(_tenant.TenantId!.Value, cancellationToken);
            if (monthlyLimit.HasValue)
            {
                var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var sentThisMonth = await _db.Submissions.AsNoTracking()
                    .CountAsync(s => s.QueuedAt >= monthStart, cancellationToken);
                if (sentThisMonth >= monthlyLimit.Value)
                {
                    throw Invalid($"Bu ay için e-belge gönderim kotanız ({monthlyLimit.Value} belge) dolmuştur.");
                }
            }
        }

        // The receiver may answer with a receipt advice, but nothing waits on it.
        var submission = EInvoiceSubmission.Create(document.DespatchId, account.ProviderKey, document.Ettn,
            document.DocumentNumber, (int)EDocumentKind.EDespatch, false, now);

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }

    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure(nameof(SendDespatchCommand.DespatchId), message) });
}

/// <summary>Sends a failed document again, once its problem is fixed.</summary>
public record RetrySubmissionCommand(Guid InvoiceId) : IRequest<SubmissionDto>, IEInvoiceRequest;

public class RetrySubmissionHandler : IRequestHandler<RetrySubmissionCommand, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public RetrySubmissionHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<SubmissionDto> Handle(RetrySubmissionCommand request, CancellationToken cancellationToken)
    {
        var submission = await _db.Submissions.FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), request.InvoiceId);

        submission.Retry(_time.GetUtcNow().UtcDateTime);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }
}

/// <summary>The document's submission, or null while it has not been sent.</summary>
public record GetSubmissionQuery(Guid InvoiceId) : IRequest<SubmissionDto?>, IEInvoiceRequest;

public class GetSubmissionHandler : IRequestHandler<GetSubmissionQuery, SubmissionDto?>
{
    private readonly IEInvoiceDbContext _db;

    public GetSubmissionHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<SubmissionDto?> Handle(GetSubmissionQuery request, CancellationToken cancellationToken)
    {
        var submission = await _db.Submissions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken);
        return submission is null ? null : SubmissionDto.From(submission);
    }
}

/// <param name="From">First queue day in Turkey's calendar; <paramref name="To"/> is the last, included.</param>
/// <param name="Search">Part of the document number, or of the receiver's name or tax number.</param>
/// <param name="Statuses">Submissions in any of these statuses; all when null or empty.</param>
public record ListSubmissionsQuery(IReadOnlyList<SubmissionStatus>? Statuses, int Page = 1, int PageSize = 20, DateOnly? From = null,
    DateOnly? To = null, string? Search = null) : IRequest<PagedResult<SubmissionDto>>, IEInvoiceRequest
{
    /// <summary>
    /// Reads a query string's status: one value or several separated by commas ("6,5"), as numbers or names.
    /// Unknown values are a validation error.
    /// </summary>
    public static IReadOnlyList<SubmissionStatus> ParseStatuses(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var statuses = new List<SubmissionStatus>();
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Enum.TryParse<SubmissionStatus>(part, true, out var status) || !Enum.IsDefined(status))
            {
                throw new ValidationException(new[] { new ValidationFailure("status", $"'{part}' bilinen bir gönderim durumu değil.") });
            }

            statuses.Add(status);
        }

        return statuses.Distinct().ToList();
    }
}

public class ListSubmissionsValidator : AbstractValidator<ListSubmissionsQuery>
{
    public ListSubmissionsValidator()
    {
        RuleForEach(q => q.Statuses).IsInEnum();
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.To).GreaterThanOrEqualTo(q => q.From).When(q => q.From.HasValue && q.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
    }
}

public class ListSubmissionsHandler : IRequestHandler<ListSubmissionsQuery, PagedResult<SubmissionDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly IDocumentPartyDirectory? _parties;

    public ListSubmissionsHandler(IEInvoiceDbContext db, IEnumerable<IDocumentPartyDirectory> parties)
    {
        _db = db;
        _parties = parties.FirstOrDefault();
    }

    public async Task<PagedResult<SubmissionDto>> Handle(ListSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Submissions.AsNoTracking();
        if (request.Statuses is { Count: > 0 })
        {
            var statuses = request.Statuses.ToList();
            query = query.Where(s => statuses.Contains(s.Status));
        }

        var from = TurkeyDateRange.StartUtc(request.From);
        if (from.HasValue)
        {
            query = query.Where(s => s.QueuedAt >= from.Value);
        }

        var to = TurkeyDateRange.EndUtcExclusive(request.To);
        if (to.HasValue)
        {
            query = query.Where(s => s.QueuedAt < to.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var text = request.Search.Trim();
            var pattern = "%" + text.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var byParty = _parties is null ? [] : (await _parties.FindAsync(text, cancellationToken)).ToList();
            query = query.Where(s => EF.Functions.Like(s.DocumentNumber.ToLower(), pattern, "\\") || byParty.Contains(s.InvoiceId));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(s => s.QueuedAt).ThenByDescending(s => s.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var names = _parties is null || items.Count == 0
            ? new Dictionary<Guid, DocumentPartyName>()
            : await _parties.GetAsync(items.Select(s => s.InvoiceId).ToList(), cancellationToken);

        var dtos = items.Select(s => names.TryGetValue(s.InvoiceId, out var party)
            ? SubmissionDto.From(s) with { ReceiverName = party.Name, ReceiverTaxNumber = party.TaxNumber }
            : SubmissionDto.From(s)).ToList();
        return new PagedResult<SubmissionDto>(dtos, request.Page, request.PageSize, total);
    }
}

/// <summary>The submissions of the given documents; documents never sent are left out.</summary>
public record GetSubmissionsQuery(IReadOnlyCollection<Guid> DocumentIds) : IRequest<IReadOnlyList<SubmissionDto>>, IEInvoiceRequest;

public class GetSubmissionsHandler : IRequestHandler<GetSubmissionsQuery, IReadOnlyList<SubmissionDto>>
{
    private readonly IEInvoiceDbContext _db;

    public GetSubmissionsHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<IReadOnlyList<SubmissionDto>> Handle(GetSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var ids = request.DocumentIds.ToList();
        var submissions = await _db.Submissions.AsNoTracking().Where(s => ids.Contains(s.InvoiceId)).ToListAsync(cancellationToken);
        return submissions.Select(SubmissionDto.From).ToList();
    }
}

// The requests below call the integrator, so they hold no database transaction while they wait.

public record RefreshSubmissionCommand(Guid InvoiceId) : IRequest<SubmissionDto>;

public class RefreshSubmissionHandler : IRequestHandler<RefreshSubmissionCommand, SubmissionDto>
{
    private readonly SubmissionProcessor _processor;

    public RefreshSubmissionHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<SubmissionDto> Handle(RefreshSubmissionCommand request, CancellationToken cancellationToken) =>
        _processor.RefreshAsync(request.InvoiceId, cancellationToken);
}

public record CancelEArchiveCommand(Guid InvoiceId, string? Reason) : IRequest<SubmissionDto>;

public class CancelEArchiveValidator : AbstractValidator<CancelEArchiveCommand>
{
    public CancelEArchiveValidator() => RuleFor(c => c.Reason).MaximumLength(500);
}

public class CancelEArchiveHandler : IRequestHandler<CancelEArchiveCommand, SubmissionDto>
{
    private readonly SubmissionProcessor _processor;

    public CancelEArchiveHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<SubmissionDto> Handle(CancelEArchiveCommand request, CancellationToken cancellationToken) =>
        _processor.CancelEArchiveAsync(request.InvoiceId, request.Reason, cancellationToken);
}

public record GetDocumentPdfQuery(Guid InvoiceId) : IRequest<DocumentFile>;

public class GetDocumentPdfHandler : IRequestHandler<GetDocumentPdfQuery, DocumentFile>
{
    private readonly SubmissionProcessor _processor;

    public GetDocumentPdfHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<DocumentFile> Handle(GetDocumentPdfQuery request, CancellationToken cancellationToken) =>
        _processor.GetPdfAsync(request.InvoiceId, cancellationToken);
}

/// <summary>Whether a buyer receives e-invoices, and at which inbox aliases.</summary>
public record FindTaxpayerQuery(string TaxNumber) : IRequest<TaxpayerInfo?>;

public class FindTaxpayerValidator : AbstractValidator<FindTaxpayerQuery>
{
    public FindTaxpayerValidator()
    {
        RuleFor(q => q.TaxNumber).NotEmpty().Matches("^([0-9]{10}|[0-9]{11})$")
            .WithMessage("Vergi numarası 10 haneli (VKN) ya da 11 haneli (TCKN) olmalı.");
    }
}

public class FindTaxpayerHandler : IRequestHandler<FindTaxpayerQuery, TaxpayerInfo?>
{
    private readonly SubmissionProcessor _processor;

    public FindTaxpayerHandler(SubmissionProcessor processor) => _processor = processor;

    public Task<TaxpayerInfo?> Handle(FindTaxpayerQuery request, CancellationToken cancellationToken) =>
        _processor.FindTaxpayerAsync(request.TaxNumber, cancellationToken);
}
