using Finance.Contracts;
using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Inbox;

/// <param name="Search">Matches the document number, the sender's name or tax number.</param>
/// <param name="ReceivedFrom">Inclusive, UTC.</param>
/// <param name="ReceivedTo">Exclusive, UTC.</param>
public record ListIncomingInvoicesQuery(IncomingInvoiceStatus? Status, string? Search, DateTime? ReceivedFrom,
    DateTime? ReceivedTo, int Page = 1, int PageSize = 20) : IRequest<PagedResult<IncomingInvoiceDto>>, IEInvoiceRequest;

public class ListIncomingInvoicesValidator : AbstractValidator<ListIncomingInvoicesQuery>
{
    public ListIncomingInvoicesValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListIncomingInvoicesHandler : IRequestHandler<ListIncomingInvoicesQuery, PagedResult<IncomingInvoiceDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public ListIncomingInvoicesHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<PagedResult<IncomingInvoiceDto>> Handle(ListIncomingInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.IncomingInvoices.AsNoTracking();
        if (request.Status.HasValue)
        {
            query = query.Where(i => i.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant()
                .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(i => EF.Functions.Like(i.DocumentNumber.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(i.SenderName.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(i.SenderTaxNumber, pattern, "\\"));
        }

        if (request.ReceivedFrom.HasValue)
        {
            query = query.Where(i => i.ReceivedAt >= request.ReceivedFrom.Value);
        }

        if (request.ReceivedTo.HasValue)
        {
            query = query.Where(i => i.ReceivedAt < request.ReceivedTo.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(i => i.ReceivedAt).ThenByDescending(i => i.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var now = _time.GetUtcNow().UtcDateTime;
        return new PagedResult<IncomingInvoiceDto>(items.Select(i => IncomingInvoiceDto.From(i, now)).ToList(),
            request.Page, request.PageSize, total);
    }
}

public record GetIncomingInvoiceQuery(Guid Id) : IRequest<IncomingInvoiceDto>, IEInvoiceRequest;

public class GetIncomingInvoiceHandler : IRequestHandler<GetIncomingInvoiceQuery, IncomingInvoiceDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public GetIncomingInvoiceHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<IncomingInvoiceDto> Handle(GetIncomingInvoiceQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _db.IncomingInvoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingInvoice), request.Id);
        return IncomingInvoiceDto.From(invoice, _time.GetUtcNow().UtcDateTime);
    }
}

public record GetInboxSyncQuery : IRequest<InboxSyncDto>, IEInvoiceRequest;

public class GetInboxSyncHandler : IRequestHandler<GetInboxSyncQuery, InboxSyncDto>
{
    private readonly IEInvoiceDbContext _db;

    public GetInboxSyncHandler(IEInvoiceDbContext db) => _db = db;

    public async Task<InboxSyncDto> Handle(GetInboxSyncQuery request, CancellationToken cancellationToken) =>
        InboxSyncDto.From(await _db.InboxSyncs.AsNoTracking().FirstOrDefaultAsync(cancellationToken));
}

// The requests below call the integrator, so they hold no database transaction while they wait.

/// <summary>Reads the inbox now, for a person who does not want to wait for the worker.</summary>
public record SyncInboxCommand : IRequest<InboxSyncResult>;

public class SyncInboxHandler : IRequestHandler<SyncInboxCommand, InboxSyncResult>
{
    private readonly InboxService _inbox;

    public SyncInboxHandler(InboxService inbox) => _inbox = inbox;

    public Task<InboxSyncResult> Handle(SyncInboxCommand request, CancellationToken cancellationToken) =>
        _inbox.SyncAsync(force: true, cancellationToken);
}

public record RefreshIncomingInvoiceCommand(Guid Id) : IRequest<IncomingInvoiceDto>;

public class RefreshIncomingInvoiceHandler : IRequestHandler<RefreshIncomingInvoiceCommand, IncomingInvoiceDto>
{
    private readonly InboxService _inbox;

    public RefreshIncomingInvoiceHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingInvoiceDto> Handle(RefreshIncomingInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.RefreshAsync(request.Id, cancellationToken);
}

public record GetIncomingInvoicePdfQuery(Guid Id) : IRequest<DocumentFile>;

public class GetIncomingInvoicePdfHandler : IRequestHandler<GetIncomingInvoicePdfQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingInvoicePdfHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingInvoicePdfQuery request, CancellationToken cancellationToken) =>
        _inbox.GetPdfAsync(request.Id, cancellationToken);
}

public record GetIncomingInvoiceUblQuery(Guid Id) : IRequest<DocumentFile>;

public class GetIncomingInvoiceUblHandler : IRequestHandler<GetIncomingInvoiceUblQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingInvoiceUblHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingInvoiceUblQuery request, CancellationToken cancellationToken) =>
        _inbox.GetUblAsync(request.Id, cancellationToken);
}

/// <summary>Records a received invoice as the company's purchase invoice, once.</summary>
public record RecordPurchaseInvoiceCommand(Guid Id, Guid? CustomerId = null, IReadOnlyList<PurchaseLineChoice>? Lines = null)
    : IRequest<PurchaseRecordResult>;

public class RecordPurchaseInvoiceHandler : IRequestHandler<RecordPurchaseInvoiceCommand, PurchaseRecordResult>
{
    private readonly InboxService _inbox;

    public RecordPurchaseInvoiceHandler(InboxService inbox) => _inbox = inbox;

    public Task<PurchaseRecordResult> Handle(RecordPurchaseInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.RecordPurchaseAsync(request.Id, request.CustomerId, request.Lines, cancellationToken);
}

public record PreviewPurchaseInvoiceQuery(Guid Id) : IRequest<PurchasePreview>;

public class PreviewPurchaseInvoiceHandler : IRequestHandler<PreviewPurchaseInvoiceQuery, PurchasePreview>
{
    private readonly InboxService _inbox;

    public PreviewPurchaseInvoiceHandler(InboxService inbox) => _inbox = inbox;

    public Task<PurchasePreview> Handle(PreviewPurchaseInvoiceQuery request, CancellationToken cancellationToken) =>
        _inbox.PreviewPurchaseAsync(request.Id, cancellationToken);
}

/// <summary>Accepts or rejects a received commercial invoice; a rejection needs a reason.</summary>
public record AnswerIncomingInvoiceCommand(Guid Id, InboxAnswer Answer, string? Reason) : IRequest<IncomingInvoiceDto>;

public class AnswerIncomingInvoiceValidator : AbstractValidator<AnswerIncomingInvoiceCommand>
{
    public AnswerIncomingInvoiceValidator()
    {
        RuleFor(c => c.Answer).IsInEnum();
        RuleFor(c => c.Reason).NotEmpty().When(c => c.Answer == InboxAnswer.Reject)
            .WithMessage("Ret için bir gerekçe gerekli.");
        RuleFor(c => c.Reason).MaximumLength(500);
    }
}

public class AnswerIncomingInvoiceHandler : IRequestHandler<AnswerIncomingInvoiceCommand, IncomingInvoiceDto>
{
    private readonly InboxService _inbox;

    public AnswerIncomingInvoiceHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingInvoiceDto> Handle(AnswerIncomingInvoiceCommand request, CancellationToken cancellationToken) =>
        _inbox.AnswerAsync(request.Id, request.Answer, request.Reason, cancellationToken);
}
