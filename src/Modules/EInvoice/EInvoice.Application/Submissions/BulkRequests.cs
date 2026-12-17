using System.IO.Compression;
using System.Text;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Common;
using EInvoice.Abstractions;
using EInvoice.Domain;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Submissions;

/// <summary>What became of one invoice of a bulk send.</summary>
/// <param name="Reason">Why it was not queued now; null when it was.</param>
public record BulkSendItem(Guid InvoiceId, bool Queued, SubmissionStatus? Status, string? Reason);

public record BulkSendResult(int Queued, int Skipped, IReadOnlyList<BulkSendItem> Items);

/// <summary>
/// Queues each invoice as <see cref="SendInvoiceCommand"/> would, one by one: an invoice that cannot go (a draft,
/// a paper invoice, one already sent) is skipped with the reason and the others still go.
/// </summary>
public record BulkSendInvoicesCommand(IReadOnlyList<Guid> InvoiceIds) : IRequest<BulkSendResult>;

public class BulkSendInvoicesValidator : AbstractValidator<BulkSendInvoicesCommand>
{
    public const int MaxInvoices = 200;

    public BulkSendInvoicesValidator()
    {
        RuleFor(c => c.InvoiceIds).NotEmpty().WithMessage("Gönderilecek fatura seçilmedi.");
        RuleFor(c => c.InvoiceIds.Count)
            .LessThanOrEqualTo(MaxInvoices)
            .WithMessage($"Tek seferde en fazla {MaxInvoices} fatura gönderilebilir.");
    }
}

public class BulkSendInvoicesHandler : IRequestHandler<BulkSendInvoicesCommand, BulkSendResult>
{
    private readonly ISender _sender;
    private readonly IEInvoiceDbContext _db;
    private readonly ILogger<BulkSendInvoicesHandler> _logger;

    public BulkSendInvoicesHandler(ISender sender, IEInvoiceDbContext db, ILogger<BulkSendInvoicesHandler> logger)
    {
        _sender = sender;
        _db = db;
        _logger = logger;
    }

    public async Task<BulkSendResult> Handle(BulkSendInvoicesCommand request, CancellationToken cancellationToken)
    {
        var ids = request.InvoiceIds.Distinct().ToList();
        var existing = (await _sender.Send(new GetSubmissionsQuery(ids), cancellationToken)).ToDictionary(s => s.InvoiceId);

        var items = new List<BulkSendItem>(ids.Count);
        foreach (var id in ids)
        {
            if (existing.TryGetValue(id, out var sent))
            {
                items.Add(new BulkSendItem(id, false, sent.Status, "Zaten gönderilmiş."));
                continue;
            }

            try
            {
                var submission = await _sender.Send(new SendInvoiceCommand(id), cancellationToken);
                items.Add(new BulkSendItem(id, true, submission.Status, null));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // Each invoice runs in its own transaction; what a failed one left tracked must not ride on the next.
                _db.ChangeTracker.Clear();
                items.Add(new BulkSendItem(id, false, null, BulkErrors.Reason(exception, _logger, id)));
            }
        }

        var queued = items.Count(i => i.Queued);
        return new BulkSendResult(queued, items.Count - queued, items);
    }
}

/// <summary>
/// The PDFs of the given sent documents in one zip. A document that was not sent, or whose PDF the integrator
/// could not give, is listed in a text file inside the zip instead.
/// </summary>
public record BulkDocumentPdfQuery(IReadOnlyList<Guid> DocumentIds) : IRequest<DocumentFile>;

public class BulkDocumentPdfValidator : AbstractValidator<BulkDocumentPdfQuery>
{
    public const int MaxDocuments = 100;

    public BulkDocumentPdfValidator()
    {
        RuleFor(c => c.DocumentIds).NotEmpty().WithMessage("İndirilecek belge seçilmedi.");
        RuleFor(c => c.DocumentIds.Count)
            .LessThanOrEqualTo(MaxDocuments)
            .WithMessage($"Tek seferde en fazla {MaxDocuments} belgenin PDF'i indirilebilir.");
    }
}

public class BulkDocumentPdfHandler : IRequestHandler<BulkDocumentPdfQuery, DocumentFile>
{
    public const string ProblemsFileName = "indirilemeyenler.txt";

    private readonly ISender _sender;
    private readonly ILogger<BulkDocumentPdfHandler> _logger;

    public BulkDocumentPdfHandler(ISender sender, ILogger<BulkDocumentPdfHandler> logger)
    {
        _sender = sender;
        _logger = logger;
    }

    public async Task<DocumentFile> Handle(BulkDocumentPdfQuery request, CancellationToken cancellationToken)
    {
        var ids = request.DocumentIds.Distinct().ToList();
        var submissions = (await _sender.Send(new GetSubmissionsQuery(ids), cancellationToken)).ToDictionary(s => s.InvoiceId);

        var files = new List<DocumentFile>();
        var problems = new List<string>();
        foreach (var id in ids)
        {
            if (!submissions.TryGetValue(id, out var submission) || submission.SentAt is null)
            {
                problems.Add($"{submission?.DocumentNumber ?? id.ToString()}: belge henüz entegratöre gönderilmedi.");
                continue;
            }

            try
            {
                files.Add(await _sender.Send(new GetDocumentPdfQuery(id), cancellationToken));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                problems.Add($"{submission.DocumentNumber}: {BulkErrors.Reason(exception, _logger, id)}");
            }
        }

        if (files.Count == 0)
        {
            throw new ValidationException(
                new[]
                {
                    new ValidationFailure(
                        nameof(BulkDocumentPdfQuery.DocumentIds),
                        "Seçili belgelerin hiçbirinin PDF'i alınamadı. " + string.Join(" ", problems)
                    )
                }
            );
        }

        return new DocumentFile(Zip(files, problems), "application/zip", $"belgeler-{DateTime.UtcNow:yyyyMMdd-HHmmss}.zip");
    }

    private static byte[] Zip(IReadOnlyList<DocumentFile> files, IReadOnlyList<string> problems)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                var name = UniqueName(names, Path.GetFileName(file.FileName));
                var entry = archive.CreateEntry(name, CompressionLevel.Fastest);
                using var stream = entry.Open();
                stream.Write(file.Content);
            }

            if (problems.Count > 0)
            {
                var entry = archive.CreateEntry(ProblemsFileName);
                using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(true));
                writer.Write(string.Join("\r\n", problems));
            }
        }

        return buffer.ToArray();
    }

    private static string UniqueName(HashSet<string> taken, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "belge.pdf";
        }

        var candidate = name;
        for (var i = 2; !taken.Add(candidate); i++)
        {
            candidate = $"{Path.GetFileNameWithoutExtension(name)} ({i}){Path.GetExtension(name)}";
        }

        return candidate;
    }
}

internal static class BulkErrors
{
    /// <summary>Why one document of a bulk request failed, in words for the person who asked.</summary>
    public static string Reason(Exception exception, ILogger logger, Guid documentId)
    {
        switch (exception)
        {
            case ValidationException validation:
                return string.Join(" ", validation.Errors.Values.SelectMany(m => m));
            case NotFoundException:
                return "Belge bulunamadı.";
            case DomainException
            or BusinessRuleValidationException
            or IntegratorRejectedException:
                return exception.Message;
            case IntegratorUnavailableException:
                return "Entegratöre şu an ulaşılamıyor.";
            default:
                logger.LogError(exception, "Bulk e-document request failed for {DocumentId}", documentId);
                return "Beklenmeyen bir hata oluştu.";
        }
    }
}
