using BuildingBlocks.Application.Common.Exceptions;
using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Common.Models;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Classification;
using BuildingBlocks.Domain.Common;
using Finance.Application.Models;
using Finance.Contracts;
using Finance.Domain.Entities;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Invoices;

/// <summary>
/// Where an invoice is on its way to GİB, as the list filters it. <see cref="Sent"/> covers documents the
/// integrator holds or delivered that await nothing else.
/// </summary>
public enum EDocumentFilter
{
    NotSent = 0,
    Queued = 1,
    Sent = 2,
    Accepted = 3,
    Rejected = 4,
    Failed = 5,
    Cancelled = 6
}

/// <summary>The invoice list's filters; the list and its export take the same ones.</summary>
/// <param name="From">First invoice day, in Turkey's calendar.</param>
/// <param name="To">Last invoice day, included.</param>
/// <param name="Q">Part of the document number, the party's name or its tax number.</param>
/// <param name="TagIds">Invoices carrying any of these tags.</param>
public record InvoiceListFilter(
    InvoiceType? InvoiceType = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Q = null,
    InvoiceStatus? Status = null,
    EDocumentFilter? EDocumentStatus = null,
    EDocumentType? DocumentType = null,
    InvoiceScenario? Scenario = null,
    InvoiceKind? Kind = null,
    CurrencyCode? Currency = null,
    decimal? MinTotal = null,
    decimal? MaxTotal = null,
    Guid? CategoryId = null,
    Guid? FolderId = null,
    IReadOnlyList<Guid>? TagIds = null);

public class InvoiceListFilterValidator : AbstractValidator<InvoiceListFilter>
{
    public InvoiceListFilterValidator()
    {
        RuleFor(f => f.Q).MaximumLength(100);
        RuleFor(f => f.InvoiceType).IsInEnum();
        RuleFor(f => f.Status).IsInEnum();
        RuleFor(f => f.EDocumentStatus).IsInEnum();
        RuleFor(f => f.DocumentType).IsInEnum();
        RuleFor(f => f.Scenario).IsInEnum();
        RuleFor(f => f.Kind).IsInEnum();
        RuleFor(f => f.Currency).IsInEnum();
        RuleFor(f => f.To).GreaterThanOrEqualTo(f => f.From).When(f => f.From.HasValue && f.To.HasValue)
            .WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
        RuleFor(f => f.TagIds).Must(t => t == null || t.Count <= 50).WithMessage("En fazla 50 etiketle filtrelenebilir.");
        RuleFor(f => f.MaxTotal).GreaterThanOrEqualTo(f => f.MinTotal).When(f => f.MinTotal.HasValue && f.MaxTotal.HasValue)
            .WithMessage("En yüksek tutar en düşükten küçük olamaz.");
    }
}

/// <summary>Invoices newest first, then by number, with where each stands at GİB.</summary>
public record ListInvoicesQuery(InvoiceListFilter Filter, int Page = 1, int PageSize = 20)
    : IRequest<PagedResult<InvoiceSummaryDto>>, IFinanceRequest;

public class ListInvoicesValidator : AbstractValidator<ListInvoicesQuery>
{
    public ListInvoicesValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
        RuleFor(q => q.Filter).SetValidator(new InvoiceListFilterValidator());
    }
}

public class ListInvoicesHandler : IRequestHandler<ListInvoicesQuery, PagedResult<InvoiceSummaryDto>>
{
    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;

    public ListInvoicesHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
        IEnumerable<IClassificationDirectory> classifications)
    {
        _db = db;
        _eDocuments = eDocuments.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
    }

    public async Task<PagedResult<InvoiceSummaryDto>> Handle(ListInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = await InvoiceList.FilterAsync(_db, _eDocuments, request.Filter, cancellationToken);

        var total = await query.CountAsync(cancellationToken);
        var invoices = await InvoiceList.Order(query)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var items = await InvoiceList.ToSummariesAsync(_eDocuments, _classifications, invoices, cancellationToken);
        return new PagedResult<InvoiceSummaryDto>(items, request.Page, request.PageSize, total);
    }
}

/// <summary>Every invoice the filter finds, as a CSV file Turkish Excel opens.</summary>
public record ExportInvoicesQuery(InvoiceListFilter Filter) : IRequest<ExportFile>, IFinanceRequest;

public class ExportInvoicesValidator : AbstractValidator<ExportInvoicesQuery>
{
    public ExportInvoicesValidator() => RuleFor(q => q.Filter).SetValidator(new InvoiceListFilterValidator());
}

public class ExportInvoicesHandler : IRequestHandler<ExportInvoicesQuery, ExportFile>
{
    /// <summary>More than this is not a list but an archive; the filter should narrow it.</summary>
    public const int MaxRows = 20_000;

    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;
    private readonly TimeProvider _time;

    public ExportInvoicesHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
        IEnumerable<IClassificationDirectory> classifications, TimeProvider time)
    {
        _db = db;
        _eDocuments = eDocuments.FirstOrDefault();
        _classifications = classifications.FirstOrDefault();
        _time = time;
    }

    public async Task<ExportFile> Handle(ExportInvoicesQuery request, CancellationToken cancellationToken)
    {
        var query = await InvoiceList.FilterAsync(_db, _eDocuments, request.Filter, cancellationToken);
        if (await query.CountAsync(cancellationToken) > MaxRows)
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(ExportInvoicesQuery.Filter),
                    $"En fazla {MaxRows:N0} fatura dışa aktarılabilir; tarih aralığını ya da filtreleri daraltın.")
            });
        }

        var invoices = await InvoiceList.Order(query).ToListAsync(cancellationToken);
        var rows = await InvoiceList.ToSummariesAsync(_eDocuments, _classifications, invoices, cancellationToken);
        var today = TurkeyTime.FromUtc(_time.GetUtcNow().UtcDateTime);
        return new ExportFile(CsvExport.Write(rows, InvoiceList.CsvColumns), CsvExport.ContentType,
            $"faturalar-{today:yyyyMMdd-HHmm}.csv");
    }
}

/// <summary>The filtering, order and shape the invoice list and its export share.</summary>
public static class InvoiceList
{
    public static async Task<IQueryable<Invoice>> FilterAsync(IFinanceDbContext db, IEDocumentStates? eDocuments,
        InvoiceListFilter filter, CancellationToken cancellationToken)
    {
        var query = db.Invoices.AsNoTracking().AsQueryable();

        if (filter.InvoiceType.HasValue)
            query = query.Where(i => i.InvoiceType == filter.InvoiceType.Value);
        if (filter.Status.HasValue)
            query = query.Where(i => i.Status == filter.Status.Value);
        if (filter.DocumentType.HasValue)
            query = query.Where(i => i.DocumentType == filter.DocumentType.Value);
        if (filter.Scenario.HasValue)
            query = query.Where(i => i.Scenario == filter.Scenario.Value);
        if (filter.Kind.HasValue)
            query = query.Where(i => i.Kind == filter.Kind.Value);
        if (filter.Currency.HasValue)
            query = query.Where(i => i.Currency == filter.Currency.Value);
        if (filter.MinTotal.HasValue)
            query = query.Where(i => i.PayableTotal >= filter.MinTotal.Value);
        if (filter.MaxTotal.HasValue)
            query = query.Where(i => i.PayableTotal <= filter.MaxTotal.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(i => i.CategoryId == filter.CategoryId.Value);
        if (filter.FolderId.HasValue)
            query = query.Where(i => i.FolderId == filter.FolderId.Value);
        if (filter.TagIds is { Count: > 0 })
        {
            // Any of the tags: the array overlap (&&) the GIN index serves.
            var tagIds = filter.TagIds.ToList();
            query = query.Where(i => i.TagIds.Any(t => tagIds.Contains(t)));
        }

        var from = TurkeyDateRange.StartUtc(filter.From);
        if (from.HasValue)
            query = query.Where(i => i.InvoiceDate >= from.Value);
        var to = TurkeyDateRange.EndUtcExclusive(filter.To);
        if (to.HasValue)
            query = query.Where(i => i.InvoiceDate < to.Value);

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var text = filter.Q.Trim();
            var pattern = "%" + text.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(i => EF.Functions.Like((i.DocumentNumber ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like((i.CustomerName ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like((i.Party.Name ?? "").ToLower(), pattern, "\\")
                                     || EF.Functions.Like(i.Party.TaxNumber ?? "", pattern, "\\"));
        }

        if (filter.EDocumentStatus.HasValue)
        {
            query = await FilterByEDocumentAsync(query, eDocuments, filter.EDocumentStatus.Value, cancellationToken);
        }

        return query;
    }

    public static IOrderedQueryable<Invoice> Order(IQueryable<Invoice> query) =>
        query.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.DocumentNumber).ThenByDescending(i => i.Id);

    public static async Task<IReadOnlyList<InvoiceSummaryDto>> ToSummariesAsync(IEDocumentStates? eDocuments,
        IClassificationDirectory? classifications, IReadOnlyList<Invoice> invoices, CancellationToken cancellationToken)
    {
        var labeler = await Classifications.LabelerAsync(classifications,
            invoices.Any(i => i.CategoryId.HasValue || i.FolderId.HasValue || i.TagIds.Count > 0), cancellationToken);
        // Only issued e-documents can have been sent.
        var candidates = invoices.Where(i => i.DocumentType != EDocumentType.None && i.Status != InvoiceStatus.Draft)
            .Select(i => i.Id).ToList();
        var states = eDocuments is null || candidates.Count == 0
            ? new Dictionary<Guid, EDocumentState>()
            : (await eDocuments.GetAsync(candidates, cancellationToken)).ToDictionary(s => s.DocumentId);

        return invoices.Select(i => InvoiceSummaryDto.From(i, states.GetValueOrDefault(i.Id), labeler)).ToList();
    }

    private static async Task<IQueryable<Invoice>> FilterByEDocumentAsync(IQueryable<Invoice> query, IEDocumentStates? eDocuments,
        EDocumentFilter filter, CancellationToken cancellationToken)
    {
        if (filter == EDocumentFilter.NotSent)
        {
            var submitted = eDocuments is null ? [] : (await eDocuments.FindAsync(null, cancellationToken)).ToList();
            return query.Where(i => !submitted.Contains(i.Id));
        }

        EDocumentSubmissionStatus[] statuses = filter switch
        {
            EDocumentFilter.Queued => [EDocumentSubmissionStatus.Queued],
            EDocumentFilter.Sent => [EDocumentSubmissionStatus.Processing, EDocumentSubmissionStatus.Delivered],
            EDocumentFilter.Accepted => [EDocumentSubmissionStatus.Accepted],
            EDocumentFilter.Rejected => [EDocumentSubmissionStatus.Rejected],
            EDocumentFilter.Failed => [EDocumentSubmissionStatus.Failed],
            EDocumentFilter.Cancelled => [EDocumentSubmissionStatus.Cancelled],
            _ => throw new ArgumentOutOfRangeException(nameof(filter))
        };
        var ids = eDocuments is null ? [] : (await eDocuments.FindAsync(statuses, cancellationToken)).ToList();
        return query.Where(i => ids.Contains(i.Id));
    }

    private static readonly Dictionary<EDocumentType, string> DocumentTypes = new()
    {
        [EDocumentType.None] = "Kağıt",
        [EDocumentType.EInvoice] = "e-Fatura",
        [EDocumentType.EArchive] = "e-Arşiv"
    };

    private static readonly Dictionary<InvoiceScenario, string> Scenarios = new()
    {
        [InvoiceScenario.Basic] = "Temel",
        [InvoiceScenario.Commercial] = "Ticari",
        [InvoiceScenario.PassengerAccompanied] = "Yolcu Beraber",
        [InvoiceScenario.Export] = "İhracat",
        [InvoiceScenario.Public] = "Kamu",
        [InvoiceScenario.EArchive] = "e-Arşiv"
    };

    private static readonly Dictionary<InvoiceKind, string> Kinds = new()
    {
        [InvoiceKind.Sale] = "Satış",
        [InvoiceKind.Return] = "İade",
        [InvoiceKind.Withholding] = "Tevkifat",
        [InvoiceKind.Exception] = "İstisna",
        [InvoiceKind.SpecialBase] = "Özel Matrah",
        [InvoiceKind.ExportRegistered] = "İhraç Kayıtlı"
    };

    private static readonly Dictionary<InvoiceStatus, string> Statuses = new()
    {
        [InvoiceStatus.Draft] = "Taslak",
        [InvoiceStatus.Issued] = "Kesildi",
        [InvoiceStatus.Cancelled] = "İptal"
    };

    private static readonly Dictionary<EDocumentSubmissionStatus, string> EDocumentStatuses = new()
    {
        [EDocumentSubmissionStatus.Queued] = "Kuyrukta",
        [EDocumentSubmissionStatus.Processing] = "GİB'e gönderildi",
        [EDocumentSubmissionStatus.Delivered] = "İletildi",
        [EDocumentSubmissionStatus.Accepted] = "Kabul edildi",
        [EDocumentSubmissionStatus.Rejected] = "Reddedildi",
        [EDocumentSubmissionStatus.Failed] = "Hatalı",
        [EDocumentSubmissionStatus.Cancelled] = "İptal edildi"
    };

    public static readonly IReadOnlyList<CsvColumn<InvoiceSummaryDto>> CsvColumns =
    [
        new("Fatura Yönü", i => i.InvoiceType == InvoiceType.Outgoing ? "Satış" : "Alış"),
        new("Belge Tipi", i => DocumentTypes.GetValueOrDefault(i.DocumentType)),
        new("Fatura No", i => i.DocumentNumber),
        new("Fatura Tarihi", i => CsvExport.Date(TurkeyTime.FromUtc(i.InvoiceDate)), false),
        new("Vade Tarihi", i => i.DueDate.HasValue ? CsvExport.Date(TurkeyTime.FromUtc(i.DueDate.Value)) : "", false),
        new("Fatura Tipi", i => Kinds.GetValueOrDefault(i.Kind)),
        new("Senaryo", i => i.Scenario.HasValue ? Scenarios.GetValueOrDefault(i.Scenario.Value) : ""),
        new("Firma Unvanı", i => i.CustomerName),
        new("VKN/TCKN", i => i.TaxNumber),
        new("Toplam", i => CsvExport.Amount(i.Total), false),
        new("Ödenecek Tutar", i => CsvExport.Amount(i.PayableTotal), false),
        new("Para Birimi", i => i.Currency.ToString().ToUpperInvariant()),
        new("Fatura Durumu", i => Statuses.GetValueOrDefault(i.Status)),
        new("E-Belge Durumu", i => i.EDocument is null ? "" : EDocumentStatuses.GetValueOrDefault(i.EDocument.Status)),
        new("ETTN", i => i.Ettn?.ToString()),
        new("Kategori", i => i.Classification?.Category),
        new("Klasör", i => i.Classification?.Folder),
        new("Etiketler", i => i.Classification is null ? "" : string.Join(", ", i.Classification.Tags.Select(t => t.Name)))
    ];
}

public record GetInvoiceByIdQuery(Guid Id) : IRequest<InvoiceDto>, IFinanceRequest;

public class GetInvoiceByIdHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto>
{
    private readonly IFinanceDbContext _db;

    public GetInvoiceByIdHandler(IFinanceDbContext db) => _db = db;

    public async Task<InvoiceDto> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _db.Invoices.AsNoTracking()
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Invoice), request.Id);

        return InvoiceDto.From(invoice);
    }
}
