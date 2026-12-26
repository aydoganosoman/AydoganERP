using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Features.CustomerLedger.Dtos;
using Finance.Domain.Entities;
using Finance.Domain.Enums;

namespace Finance.Application.Features.CustomerLedger.Queries.ExportCustomerStatement;

public sealed class ExportCustomerStatementQueryHandler : IQueryHandler<ExportCustomerStatementQuery, ExportFile>
{
    private readonly ISender _sender;
    private readonly TimeProvider _time;

    private static readonly Dictionary<LedgerSourceType, string> Sources = new()
    {
        [LedgerSourceType.OpeningBalance] = "Devir / Açılış",
        [LedgerSourceType.Invoice] = "Fatura",
        [LedgerSourceType.InvoiceCancellation] = "Fatura İptal",
        [LedgerSourceType.Collection] = "Tahsilat",
        [LedgerSourceType.Payment] = "Ödeme",
        [LedgerSourceType.TransactionReversal] = "Ters Kayıt",
        [LedgerSourceType.CheckReceived] = "Çek/Senet Alındı",
        [LedgerSourceType.CheckIssued] = "Çek/Senet Verildi",
        [LedgerSourceType.CheckEndorsed] = "Ciro",
        [LedgerSourceType.CheckBounced] = "Karşılıksız",
        [LedgerSourceType.CheckCancelled] = "Çek/Senet İptal",
        [LedgerSourceType.SalesReceipt] = "Satış Fişi",
        [LedgerSourceType.PurchaseReceipt] = "Alış Fişi",
        [LedgerSourceType.SalesReturnReceipt] = "Satıştan İade Fişi",
        [LedgerSourceType.PurchaseReturnReceipt] = "Alıştan İade Fişi",
        [LedgerSourceType.ReceiptCancellation] = "Fiş İptal",
        [LedgerSourceType.ReceiptConvertedToInvoice] = "Fişten Faturaya Devir"
    };

    private static readonly CsvColumn<CustomerStatementEntryDto>[] Columns =
    [
        new("Tarih", e => CsvExport.Date(TurkeyTime.FromUtc(e.EntryDate)), false),
        new("Belge No", e => e.DocumentNumber),
        new("Kaynak", e => Sources.GetValueOrDefault(e.SourceType, e.SourceType.ToString())),
        new("Açıklama", e => e.Description),
        new("Borç", e => CsvExport.Amount(e.Debit), false),
        new("Alacak", e => CsvExport.Amount(e.Credit), false),
        new("Yürüyen Bakiye", e => CsvExport.Amount(e.RunningBalance), false),
        new("Kur", e => e.ExchangeRate.ToString("0.######", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), false),
        new("TL Karşılığı", e => CsvExport.Amount(e.TryAmount), false),
        new("Resmî", e => e.IsOfficial ? "Evet" : "Hayır", false)
    ];

    public ExportCustomerStatementQueryHandler(ISender sender, TimeProvider time)
    {
        _sender = sender;
        _time = time;
    }

    public async Task<ExportFile> Handle(ExportCustomerStatementQuery request, CancellationToken cancellationToken)
    {
        var statement = await _sender.Send(
            new GetCustomerStatement.GetCustomerStatementQuery(
                request.CustomerId, request.Currency, request.From, request.To, request.Scope),
            cancellationToken);

        var today = TurkeyTime.FromUtc(_time.GetUtcNow().UtcDateTime);
        return new ExportFile(
            CsvExport.Write(statement.Entries, Columns),
            CsvExport.ContentType,
            $"cari-ekstre-{statement.Currency.ToLowerInvariant()}-{today:yyyyMMdd-HHmm}.csv");
    }
}
