using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Common.Models;
using Finance.Application.Abstractions;
using Finance.Application.Features.Classification.Common;
using Finance.Application.Features.Invoices.Dtos;
using Finance.Contracts;
using Finance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using Finance.Contracts.Enums;
using Finance.Domain.Enums;

namespace Finance.Application.Features.Invoices.Common;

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
        if (filter.IsReturn.HasValue)
            query = filter.IsReturn.Value
                ? query.Where(i => i.Kind == InvoiceKind.Return)
                : query.Where(i => i.Kind != InvoiceKind.Return);
        if (!string.IsNullOrWhiteSpace(filter.Currency))
        {
            var currency = filter.Currency.Trim().ToUpperInvariant();
            query = query.Where(i => i.Currency == currency);
        }
        if (filter.MinTotal.HasValue)
            query = query.Where(i => i.PayableTotal >= filter.MinTotal.Value);
        if (filter.MaxTotal.HasValue)
            query = query.Where(i => i.PayableTotal <= filter.MaxTotal.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(i => i.CategoryId == filter.CategoryId.Value);
        if (filter.BranchId.HasValue)
            query = query.Where(i => i.BranchId == filter.BranchId.Value);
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

    public static async Task<IReadOnlyList<InvoiceSummaryDto>> ToSummariesAsync(IFinanceDbContext db, IEDocumentStates? eDocuments,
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

        var branchIds = invoices.Select(i => i.BranchId).Distinct().ToList();
        var branches = branchIds.Count == 0
            ? new Dictionary<Guid, (string Code, string Name)>()
            : await db.BranchSnapshots.AsNoTracking()
                .Where(b => branchIds.Contains(b.Id))
                .ToDictionaryAsync(b => b.Id, b => (b.Code, b.Name), cancellationToken);

        return invoices.Select(i =>
        {
            var hasBranch = branches.TryGetValue(i.BranchId, out var branch);
            return InvoiceSummaryDto.From(
                i,
                states.GetValueOrDefault(i.Id),
                labeler,
                hasBranch ? branch.Code : null,
                hasBranch ? branch.Name : null);
        }).ToList();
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
        new("Fatura Yönü", i => (i.InvoiceType, i.Kind == InvoiceKind.Return) switch
        {
            (InvoiceType.Outgoing, true) => "Alıştan İade",
            (InvoiceType.Incoming, true) => "Satıştan İade",
            (InvoiceType.Outgoing, false) => "Satış",
            _ => "Alış"
        }),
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
        new("Para Birimi", i => i.Currency),
        new("Fatura Durumu", i => Statuses.GetValueOrDefault(i.Status)),
        new("E-Belge Durumu", i => i.EDocument is null ? "" : EDocumentStatuses.GetValueOrDefault(i.EDocument.Status)),
        new("ETTN", i => i.Ettn?.ToString()),
        new("Kategori", i => i.Classification?.Category),
        new("Klasör", i => i.Classification?.Folder),
        new("Etiketler", i => i.Classification is null ? "" : string.Join(", ", i.Classification.Tags.Select(t => t.Name)))
    ];
}
