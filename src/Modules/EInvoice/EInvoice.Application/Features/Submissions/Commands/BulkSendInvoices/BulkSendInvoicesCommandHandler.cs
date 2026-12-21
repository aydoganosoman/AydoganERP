using BuildingBlocks.Application.Messaging;
using EInvoice.Application.Abstractions;
using EInvoice.Application.Features.Submissions.Commands.SendInvoice;
using EInvoice.Application.Features.Submissions.Common;
using EInvoice.Application.Features.Submissions.Dtos;
using EInvoice.Application.Features.Submissions.Queries.GetSubmissions;
using Microsoft.Extensions.Logging;

namespace EInvoice.Application.Features.Submissions.Commands.BulkSendInvoices;

public class BulkSendInvoicesCommandHandler : ICommandHandler<BulkSendInvoicesCommand, BulkSendResult>
{
    private readonly ISender _sender;
    private readonly IEInvoiceDbContext _db;
    private readonly ILogger<BulkSendInvoicesCommandHandler> _logger;

    public BulkSendInvoicesCommandHandler(ISender sender, IEInvoiceDbContext db, ILogger<BulkSendInvoicesCommandHandler> logger)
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
