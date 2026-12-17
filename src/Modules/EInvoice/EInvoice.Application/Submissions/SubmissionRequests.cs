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

    public SendInvoiceHandler(IEInvoiceDbContext db, IInvoiceDocumentReader documents, IEInvoiceCredentialStore credentials,
        IntegratorRegistry integrators, ITenantContext tenant, TimeProvider time)
    {
        _db = db;
        _documents = documents;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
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

        var awaitsAnswer = document is { DocumentKind: EDocumentKind.EInvoice, Scenario: DocumentScenario.Commercial };
        var submission = EInvoiceSubmission.Create(document.InvoiceId, account.ProviderKey, document.Ettn,
            document.DocumentNumber, (int)document.DocumentKind, awaitsAnswer, _time.GetUtcNow().UtcDateTime);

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

    public SendDespatchHandler(IEInvoiceDbContext db, IDespatchDocumentReader despatches, IEInvoiceCredentialStore credentials,
        IntegratorRegistry integrators, ITenantContext tenant, TimeProvider time)
    {
        _db = db;
        _despatches = despatches;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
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

        // The receiver may answer with a receipt advice, but nothing waits on it.
        var submission = EInvoiceSubmission.Create(document.DespatchId, account.ProviderKey, document.Ettn,
            document.DocumentNumber, (int)EDocumentKind.EDespatch, false, _time.GetUtcNow().UtcDateTime);

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }

    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure(nameof(SendDespatchCommand.DespatchId), message) });
}

/// <summary>Sends again a document that failed before reaching the integrator, once its problem is fixed.</summary>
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

public record GetSubmissionQuery(Guid InvoiceId) : IRequest<SubmissionDto>, IEInvoiceRequest;

public class GetSubmissionHandler : IRequestHandler<GetSubmissionQuery, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;

    public GetSubmissionHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<SubmissionDto> Handle(GetSubmissionQuery request, CancellationToken cancellationToken)
    {
        var submission = await _db.Submissions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.InvoiceId == request.InvoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), request.InvoiceId);
        return SubmissionDto.From(submission);
    }
}

public record ListSubmissionsQuery(SubmissionStatus? Status, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<SubmissionDto>>, IEInvoiceRequest;

public class ListSubmissionsValidator : AbstractValidator<ListSubmissionsQuery>
{
    public ListSubmissionsValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListSubmissionsHandler : IRequestHandler<ListSubmissionsQuery, PagedResult<SubmissionDto>>
{
    private readonly IEInvoiceDbContext _db;

    public ListSubmissionsHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<PagedResult<SubmissionDto>> Handle(ListSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Submissions.AsNoTracking();
        if (request.Status.HasValue)
        {
            query = query.Where(s => s.Status == request.Status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(s => s.QueuedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<SubmissionDto>(items.Select(SubmissionDto.From).ToList(), request.Page, request.PageSize, total);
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
