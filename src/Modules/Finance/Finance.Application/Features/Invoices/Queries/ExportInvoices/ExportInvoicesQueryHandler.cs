using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Abstractions;
using Finance.Application.Features.Invoices.Common;
using Finance.Contracts;
using Finance.Domain.Entities;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;
using ValidationException = BuildingBlocks.Application.Common.Exceptions.ValidationException;

namespace Finance.Application.Features.Invoices.Queries.ExportInvoices;

public class ExportInvoicesQueryHandler : IQueryHandler<ExportInvoicesQuery, ExportFile>
{
    /// <summary>More than this is not a list but an archive; the filter should narrow it.</summary>
    public const int MaxRows = 20_000;

    private readonly IFinanceDbContext _db;
    private readonly IEDocumentStates? _eDocuments;
    private readonly IClassificationDirectory? _classifications;
    private readonly TimeProvider _time;

    public ExportInvoicesQueryHandler(IFinanceDbContext db, IEnumerable<IEDocumentStates> eDocuments,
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
        var rows = await InvoiceList.ToSummariesAsync(_db, _eDocuments, _classifications, invoices, cancellationToken);
        var today = TurkeyTime.FromUtc(_time.GetUtcNow().UtcDateTime);
        return new ExportFile(CsvExport.Write(rows, InvoiceList.CsvColumns), CsvExport.ContentType,
            $"faturalar-{today:yyyyMMdd-HHmm}.csv");
    }
}
