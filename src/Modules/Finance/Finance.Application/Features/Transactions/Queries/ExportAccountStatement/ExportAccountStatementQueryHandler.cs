using System.Globalization;
using BuildingBlocks.Application.Common.Export;
using BuildingBlocks.Application.Messaging;
using Finance.Application.Features.Transactions.Dtos;
using Finance.Domain.Entities;

namespace Finance.Application.Features.Transactions.Queries.ExportAccountStatement;

public sealed class ExportAccountStatementQueryHandler : IQueryHandler<ExportAccountStatementQuery, ExportFile>
{
    private readonly ISender _sender;
    private readonly TimeProvider _time;

    private static readonly CsvColumn<AccountStatementEntryDto>[] Columns =
    [
        new("Tarih", e => CsvExport.Date(TurkeyTime.FromUtc(e.MovementDate)), false),
        new("Belge No", e => e.DocumentNumber),
        new("Açıklama", e => e.Description),
        new("Giriş", e => CsvExport.Amount(e.AmountIn), false),
        new("Çıkış", e => CsvExport.Amount(e.AmountOut), false),
        new("Yürüyen Bakiye", e => CsvExport.Amount(e.RunningBalance), false),
        new("Kur", e => e.ExchangeRate.ToString("0.######", CultureInfo.GetCultureInfo("tr-TR")), false),
        new("TL Karşılığı", e => CsvExport.Amount(e.TryAmount), false)
    ];

    public ExportAccountStatementQueryHandler(ISender sender, TimeProvider time)
    {
        _sender = sender;
        _time = time;
    }

    public async Task<ExportFile> Handle(ExportAccountStatementQuery request, CancellationToken cancellationToken)
    {
        var statement = await _sender.Send(
            new GetAccountStatement.GetAccountStatementQuery(request.AccountId, request.From, request.To),
            cancellationToken);

        var today = TurkeyTime.FromUtc(_time.GetUtcNow().UtcDateTime);
        return new ExportFile(
            CsvExport.Write(statement.Entries, Columns),
            CsvExport.ContentType,
            $"hesap-ekstre-{statement.Currency.ToLowerInvariant()}-{today:yyyyMMdd-HHmm}.csv");
    }
}
