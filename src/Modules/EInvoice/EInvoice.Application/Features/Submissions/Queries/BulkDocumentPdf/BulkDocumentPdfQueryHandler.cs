using System.IO.Compression;
using System.Text;
using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Application.Features.Submissions.Common;
using EInvoice.Application.Features.Submissions.Queries.GetDocumentPdf;
using EInvoice.Application.Features.Submissions.Queries.GetSubmissions;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace EInvoice.Application.Features.Submissions.Queries.BulkDocumentPdf;

public class BulkDocumentPdfQueryHandler : IQueryHandler<BulkDocumentPdfQuery, DocumentFile>
{
    public const string ProblemsFileName = "indirilemeyenler.txt";

    private readonly ISender _sender;
    private readonly ILogger<BulkDocumentPdfQueryHandler> _logger;

    public BulkDocumentPdfQueryHandler(ISender sender, ILogger<BulkDocumentPdfQueryHandler> logger)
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
