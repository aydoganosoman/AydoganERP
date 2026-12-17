using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using EInvoice.Abstractions;
using EInvoice.Domain;
using EInvoice.Ubl;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EInvoice.Application.Inbox;

/// <param name="Search">Matches the document number, the sender's name or tax number.</param>
/// <param name="ReceivedFrom">Received at or after; <paramref name="ReceivedTo"/> is exclusive.</param>
public record ListIncomingDespatchesQuery(IncomingDespatchStatus? Status, string? Search, int Page = 1, int PageSize = 20,
    DateTime? ReceivedFrom = null, DateTime? ReceivedTo = null) : IRequest<PagedResult<IncomingDespatchDto>>, IEInvoiceRequest;

public class ListIncomingDespatchesValidator : AbstractValidator<ListIncomingDespatchesQuery>
{
    public ListIncomingDespatchesValidator()
    {
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.Search).MaximumLength(100);
        RuleFor(q => q.Page).GreaterThan(0);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}

public class ListIncomingDespatchesHandler : IRequestHandler<ListIncomingDespatchesQuery, PagedResult<IncomingDespatchDto>>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public ListIncomingDespatchesHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<PagedResult<IncomingDespatchDto>> Handle(ListIncomingDespatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.IncomingDespatches.AsNoTracking();
        if (request.Status.HasValue)
        {
            query = query.Where(d => d.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = "%" + request.Search.Trim().ToLowerInvariant()
                .Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(d => EF.Functions.Like(d.DocumentNumber.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.SenderName.ToLower(), pattern, "\\")
                                     || EF.Functions.Like(d.SenderTaxNumber, pattern, "\\"));
        }

        if (request.ReceivedFrom.HasValue)
        {
            query = query.Where(d => d.ReceivedAt >= request.ReceivedFrom.Value);
        }

        if (request.ReceivedTo.HasValue)
        {
            query = query.Where(d => d.ReceivedAt < request.ReceivedTo.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(d => d.ReceivedAt).ThenByDescending(d => d.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        var now = _time.GetUtcNow().UtcDateTime;
        return new PagedResult<IncomingDespatchDto>(items.Select(d => IncomingDespatchDto.From(d, now)).ToList(),
            request.Page, request.PageSize, total);
    }
}

public record GetIncomingDespatchQuery(Guid Id) : IRequest<IncomingDespatchDto>, IEInvoiceRequest;

public class GetIncomingDespatchHandler : IRequestHandler<GetIncomingDespatchQuery, IncomingDespatchDto>
{
    private readonly IEInvoiceDbContext _db;
    private readonly TimeProvider _time;

    public GetIncomingDespatchHandler(IEInvoiceDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    public async Task<IncomingDespatchDto> Handle(GetIncomingDespatchQuery request, CancellationToken cancellationToken)
    {
        var despatch = await _db.IncomingDespatches.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(IncomingDespatch), request.Id);
        return IncomingDespatchDto.From(despatch, _time.GetUtcNow().UtcDateTime);
    }
}

// The requests below call the integrator, so they hold no database transaction while they wait.

public record GetIncomingDespatchPdfQuery(Guid Id) : IRequest<DocumentFile>;

public class GetIncomingDespatchPdfHandler : IRequestHandler<GetIncomingDespatchPdfQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchPdfHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingDespatchPdfQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchPdfAsync(request.Id, cancellationToken);
}

public record GetIncomingDespatchUblQuery(Guid Id) : IRequest<DocumentFile>;

public class GetIncomingDespatchUblHandler : IRequestHandler<GetIncomingDespatchUblQuery, DocumentFile>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchUblHandler(InboxService inbox) => _inbox = inbox;

    public Task<DocumentFile> Handle(GetIncomingDespatchUblQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchUblAsync(request.Id, cancellationToken);
}

public record GetIncomingDespatchLinesQuery(Guid Id) : IRequest<IReadOnlyList<ReceivedDespatchLine>>;

public class GetIncomingDespatchLinesHandler : IRequestHandler<GetIncomingDespatchLinesQuery, IReadOnlyList<ReceivedDespatchLine>>
{
    private readonly InboxService _inbox;

    public GetIncomingDespatchLinesHandler(InboxService inbox) => _inbox = inbox;

    public Task<IReadOnlyList<ReceivedDespatchLine>> Handle(GetIncomingDespatchLinesQuery request, CancellationToken cancellationToken) =>
        _inbox.GetDespatchLinesAsync(request.Id, cancellationToken);
}

/// <summary>Answers a received despatch with a receipt advice; lines left out were received in full.</summary>
public record SendReceiptAdviceCommand(Guid Id, DateTime DeliveredAt, string? Note, IReadOnlyList<ReceiptLineInput>? Lines)
    : IRequest<IncomingDespatchDto>;

public class SendReceiptAdviceValidator : AbstractValidator<SendReceiptAdviceCommand>
{
    public SendReceiptAdviceValidator()
    {
        RuleFor(c => c.DeliveredAt).NotEmpty();
        RuleFor(c => c.Note).MaximumLength(500);
        RuleFor(c => c.Lines).Must(lines => lines is null || lines.Select(l => l.LineId?.Trim()).Distinct().Count() == lines.Count)
            .WithMessage("Her satır bir kez yanıtlanabilir.");
        RuleForEach(c => c.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.LineId).NotEmpty().MaximumLength(50);
            line.RuleFor(l => l.ReceivedQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.RejectedQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.ShortQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.OversupplyQuantity).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.RejectReason).NotEmpty().When(l => l.RejectedQuantity > 0)
                .WithMessage("Ret için bir gerekçe gerekli.");
            line.RuleFor(l => l.RejectReason).MaximumLength(500);
        });
    }
}

public class SendReceiptAdviceHandler : IRequestHandler<SendReceiptAdviceCommand, IncomingDespatchDto>
{
    private readonly InboxService _inbox;

    public SendReceiptAdviceHandler(InboxService inbox) => _inbox = inbox;

    public Task<IncomingDespatchDto> Handle(SendReceiptAdviceCommand request, CancellationToken cancellationToken) =>
        _inbox.SendReceiptAdviceAsync(request.Id, request.DeliveredAt, request.Note, request.Lines ?? [], cancellationToken);
}
