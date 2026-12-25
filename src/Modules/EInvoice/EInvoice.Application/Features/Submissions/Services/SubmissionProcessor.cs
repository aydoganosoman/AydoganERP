using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Abstractions;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Domain;
using Finance.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SystemReference.Contracts;
using TenantManagement.Contracts;
using EInvoice.Abstractions.Enums;
using EInvoice.Domain.Enums;
using Finance.Contracts.Enums;

namespace EInvoice.Application.Features.Submissions.Services;

/// <summary>
/// Moves one submission a step forward: sends it, or reads its status. Runs under the submission's company.
/// No database transaction is held while the integrator is called; the worker's lease keeps others away.
/// </summary>
public class SubmissionProcessor
{
    private readonly IEInvoiceDbContext _db;
    private readonly IInvoiceDocumentReader _documents;
    private readonly IDespatchDocumentReader _despatches;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantDirectory _companies;
    private readonly IPlaceDirectory _places;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly ILogger<SubmissionProcessor> _logger;

    public SubmissionProcessor(IEInvoiceDbContext db, IInvoiceDocumentReader documents, IDespatchDocumentReader despatches,
        IEInvoiceCredentialStore credentials, IntegratorRegistry integrators, ITenantDirectory companies, IPlaceDirectory places,
        ITenantContext tenant, TimeProvider time, ILogger<SubmissionProcessor> logger)
    {
        _despatches = despatches;
        _companies = companies;
        _places = places;
        _db = db;
        _documents = documents;
        _credentials = credentials;
        _integrators = integrators;
        _tenant = tenant;
        _time = time;
        _logger = logger;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    /// <summary>Does whatever the submission is due for. Used by the worker.</summary>
    public async Task ProcessAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var submission = await LoadAsync(s => s.Id == submissionId, cancellationToken);
        if (submission is null)
        {
            return;
        }

        if (submission.Status == SubmissionStatus.Queued)
        {
            await SendAsync(submission, cancellationToken);
        }
        else if (submission.IsSent && !submission.IsSettled())
        {
            await CheckStatusAsync(submission, cancellationToken);
        }
    }

    /// <summary>Reads the status now, for a person who does not want to wait for the worker.</summary>
    public async Task<SubmissionDto> RefreshAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        var submission = await LoadAsync(s => s.InvoiceId == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), invoiceId);

        if (!submission.IsSent)
        {
            throw new DomainException("Belge henüz entegratöre ulaşmadı.");
        }

        var (account, integrator) = await ConnectAsync(submission.ProviderKey, cancellationToken);
        var status = await CallAsync(() => integrator.GetStatusAsync(account, submission.Ettn,
            (EDocumentKind)submission.DocumentKind, cancellationToken), cancellationToken);

        if (status is null)
        {
            submission.MarkStatusCheckFailed("Entegratör bu belgeyi henüz tanımıyor.", Now);
        }
        else
        {
            submission.ApplyStatus(ToSubmissionStatus(status.State), status.ProviderStatus, status.Detail, Now);
        }

        await SaveAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }

    /// <summary>
    /// Cancels a sent e-archive invoice at GİB, then the invoice itself. GİB is asked first: an invoice cancelled
    /// here but standing at GİB would be worse than the other way round, which a second try puts right.
    /// </summary>
    public async Task<SubmissionDto> CancelEArchiveAsync(Guid invoiceId, string? reason, CancellationToken cancellationToken)
    {
        var submission = await LoadAsync(s => s.InvoiceId == invoiceId, cancellationToken)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), invoiceId);

        if (submission.Status != SubmissionStatus.Cancelled)
        {
            if (!submission.CanCancel)
            {
                submission.MarkCancelled(reason, Now); // throws with the reason it cannot be
            }

            var (account, integrator) = await ConnectAsync(submission.ProviderKey, cancellationToken);
            await CallAsync(async () =>
            {
                await integrator.CancelEArchiveAsync(account, submission.Ettn, Now, cancellationToken);
                return true;
            }, cancellationToken);

            submission.MarkCancelled(reason, Now);
            await SaveAsync(cancellationToken);
        }

        await _documents.MarkCancelledAsync(invoiceId, cancellationToken);
        return SubmissionDto.From(submission);
    }

    public async Task<DocumentFile> GetPdfAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        var submission = await LoadAsync(s => s.InvoiceId == invoiceId, cancellationToken, asNoTracking: true)
            ?? throw new NotFoundException(nameof(EInvoiceSubmission), invoiceId);

        if (!submission.IsSent)
        {
            throw new DomainException("Belge henüz entegratöre ulaşmadı.");
        }

        var (account, integrator) = await ConnectAsync(submission.ProviderKey, cancellationToken);
        return await CallAsync(() => integrator.GetPdfAsync(account, submission.Ettn, (EDocumentKind)submission.DocumentKind,
            cancellationToken), cancellationToken);
    }

    public async Task<TaxpayerInfo?> FindTaxpayerAsync(string taxNumber, CancellationToken cancellationToken)
    {
        var (account, integrator) = await ConnectAsync(null, cancellationToken);
        return await CallAsync(() => integrator.FindTaxpayerAsync(account, taxNumber, cancellationToken), cancellationToken);
    }

    private async Task SendAsync(EInvoiceSubmission submission, CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken);
        if (account is null)
        {
            submission.MarkSendFailed("Firmanın aktif bir e-fatura hesabı yok.", Now);
            await SaveAsync(cancellationToken);
            return;
        }

        if (!string.Equals(account.ProviderKey, submission.ProviderKey, StringComparison.OrdinalIgnoreCase))
        {
            submission.AssignProvider(account.ProviderKey);
        }

        var integrator = _integrators.Find(account.ProviderKey);
        var kind = (EDocumentKind)submission.DocumentKind;
        Func<SellerParty, Task<SendResult>>? send = null;
        if (integrator is not null && kind == EDocumentKind.EDespatch)
        {
            if (await _despatches.GetIssuedAsync(submission.InvoiceId, cancellationToken) is { } despatch)
            {
                send = seller => integrator.SendDespatchAsync(account, despatch, seller, cancellationToken);
            }
        }
        else if (integrator is not null
                 && await _documents.GetIssuedEDocumentAsync(submission.InvoiceId, cancellationToken) is { } document)
        {
            send = seller => integrator.SendAsync(account, document, seller, cancellationToken);
        }

        if (integrator is null || send is null)
        {
            submission.MarkRejectedOnSend(integrator is null
                ? $"'{account.ProviderKey}' entegratörü desteklenmiyor."
                : kind == EDocumentKind.EDespatch
                    ? "İrsaliye artık düzenlenmiş bir e-irsaliye değil."
                    : "Fatura artık düzenlenmiş bir e-belge değil.");
            await SaveAsync(cancellationToken);
            return;
        }

        try
        {
            // An earlier attempt may have arrived even though its answer was lost; the ETTN tells. A record in
            // error there is what a retry replaces, so it does not count as arrived.
            var existing = submission.SendAttempts > 0
                ? await integrator.GetStatusAsync(account, submission.Ettn, kind, cancellationToken)
                : null;

            if (existing is null or { State: DocumentState.Failed })
            {
                var seller = await LoadSellerAsync(cancellationToken);
                var result = await send(seller);
                submission.MarkSent(result.ProviderReference, Now);
            }
            else
            {
                submission.MarkSent(null, Now);
                submission.ApplyStatus(ToSubmissionStatus(existing.State), existing.ProviderStatus, existing.Detail, Now);
            }
        }
        catch (IntegratorRejectedException rejected)
        {
            submission.MarkRejectedOnSend(rejected.Message);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Sending e-document {SubmissionId} failed (attempt {Attempt})",
                submission.Id, submission.SendAttempts + 1);
            submission.MarkSendFailed(exception.Message, Now);
        }

        await SaveAsync(cancellationToken);
    }

    /// <summary>The company as it stands now; documents are sent soon after they are issued.</summary>
    private async Task<SellerParty> LoadSellerAsync(CancellationToken cancellationToken)
    {
        var company = await _companies.GetCompanyProfileAsync(RequireTenant(), RequireCompany(), cancellationToken)
                      ?? throw new IntegratorRejectedException("Belgeyi düzenleyen firma bulunamadı.");
        var places = await _places.GetNamesAsync(company.CityId, company.DistrictId, cancellationToken);
        return new SellerParty(company.Name, company.TaxNumber, company.TaxOffice, places.City, places.District,
            company.AddressLine, company.Email, company.Phone, company.Website, company.MersisNo, company.TradeRegisterNo);
    }

    private async Task CheckStatusAsync(EInvoiceSubmission submission, CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken);
        var integrator = account is null ? null : _integrators.Find(submission.ProviderKey);

        try
        {
            var status = account is null || integrator is null
                ? null
                : await integrator.GetStatusAsync(account, submission.Ettn, (EDocumentKind)submission.DocumentKind,
                    cancellationToken);

            if (status is null)
            {
                submission.MarkStatusCheckFailed("Durum okunamadı.", Now);
            }
            else
            {
                submission.ApplyStatus(ToSubmissionStatus(status.State), status.ProviderStatus, status.Detail, Now);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Reading the status of e-document {SubmissionId} failed", submission.Id);
            submission.MarkStatusCheckFailed(exception.Message, Now);
        }

        await SaveAsync(cancellationToken);
    }

    private async Task<(EInvoiceCredentials Account, IEInvoiceIntegrator Integrator)> ConnectAsync(string? providerKey,
        CancellationToken cancellationToken)
    {
        var account = await _credentials.GetActiveAsync(RequireTenant(), RequireCompany(), cancellationToken)
            ?? throw new DomainException("Firmanın aktif bir e-fatura hesabı yok.");
        var integrator = _integrators.Find(providerKey ?? account.ProviderKey)
            ?? throw new DomainException($"'{providerKey ?? account.ProviderKey}' entegratörü desteklenmiyor.");
        return (account, integrator);
    }

    /// <summary>For calls a person waits on: a refusal reads as a business error, anything else as unavailable.</summary>
    private async Task<T> CallAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception exception) when (exception is not (IntegratorRejectedException or IntegratorUnavailableException)
                                          && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "E-document integrator call failed");
            throw new IntegratorUnavailableException("Entegratöre ulaşılamadı.", exception);
        }
    }

    private async Task<EInvoiceSubmission?> LoadAsync(System.Linq.Expressions.Expression<Func<EInvoiceSubmission, bool>> filter,
        CancellationToken cancellationToken, bool asNoTracking = false)
    {
        RequireCompany();
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var query = asNoTracking ? _db.Submissions.AsNoTracking() : _db.Submissions;
        var submission = await query.FirstOrDefaultAsync(filter, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return submission;
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private Guid RequireTenant() => _tenant.TenantId ?? throw new ForbiddenAccessException();

    private Guid RequireCompany() => _tenant.CompanyId ?? throw new ForbiddenAccessException();

    private static SubmissionStatus ToSubmissionStatus(DocumentState state) => state switch
    {
        DocumentState.Processing => SubmissionStatus.Processing,
        DocumentState.Delivered => SubmissionStatus.Delivered,
        DocumentState.Accepted => SubmissionStatus.Accepted,
        DocumentState.Rejected => SubmissionStatus.Rejected,
        DocumentState.Failed => SubmissionStatus.Failed,
        DocumentState.Cancelled => SubmissionStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
    };
}
