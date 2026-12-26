using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Interfaces;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Domain;
using Finance.Contracts;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using TenantManagement.Contracts;
using Finance.Contracts.Enums;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Features.Submissions.Commands.SendInvoice;

public class SendInvoiceCommandHandler : ICommandHandler<SendInvoiceCommand, SubmissionDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly IInvoiceDocumentReader _documents;
    private readonly IEInvoiceCredentialStore _credentials;
    private readonly IntegratorRegistry _integrators;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _time;
    private readonly ITenantDirectory? _directory;

    public SendInvoiceCommandHandler(IEInvoiceDbContext db, IInvoiceDocumentReader documents, IEInvoiceCredentialStore credentials,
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
        submission.BranchId = document.BranchId;

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync(cancellationToken);
        return SubmissionDto.From(submission);
    }

    private static ValidationException Invalid(string message) =>
        new(new[] { new ValidationFailure(nameof(SendInvoiceCommand.InvoiceId), message) });
}
