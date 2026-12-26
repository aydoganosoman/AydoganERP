using Finance.Contracts;
using Finance.Domain.Entities;
using Finance.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Finance.Domain.Enums;

namespace Finance.Infrastructure.Services;

public class DespatchDocumentReader : IDespatchDocumentReader
{
    private readonly FinanceDbContext _db;

    public DespatchDocumentReader(FinanceDbContext db) => _db = db;

    public async Task<DespatchDocument?> GetIssuedAsync(Guid despatchId, CancellationToken cancellationToken = default)
    {
        // RLS only shows rows inside a transaction; join the caller's when there is one.
        var ownTransaction = _db.Database.CurrentTransaction is null
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            var despatch = await _db.Despatches.AsNoTracking()
                .Include(d => d.Lines)
                .FirstOrDefaultAsync(d => d.Id == despatchId && d.Status == DespatchStatus.Issued, cancellationToken);

            return despatch is { DocumentNumber: not null, Ettn: not null } ? ToDocument(despatch) : null;
        }
        finally
        {
            if (ownTransaction is not null)
            {
                await ownTransaction.DisposeAsync();
            }
        }
    }

    private static DespatchDocument ToDocument(Despatch d)
    {
        var p = d.Party;
        var receiver = new InvoiceDocumentParty(p.TaxNumber ?? "", p.Name ?? "", p.TaxOffice, p.Country ?? "Türkiye",
            p.City ?? "", p.District ?? "", p.AddressLine, p.Email, p.Phone, p.PkAlias);
        var delivery = d.DeliveryCity is null
            ? receiver
            : receiver with { City = d.DeliveryCity, District = d.DeliveryDistrict ?? "", AddressLine = d.DeliveryAddressLine };
        var t = d.Transport;

        return new DespatchDocument(d.Id, d.DocumentNumber!, d.Ettn!.Value, d.DespatchDate, d.ShipmentDate, receiver, delivery,
            new DespatchDocumentTransport(t.CarrierTaxNumber, t.CarrierName, t.DriverName, t.DriverSurname, t.DriverIdNumber,
                t.VehiclePlate, t.TrailerPlate, t.CarrierCity, t.CarrierDistrict),
            d.Notes,
            d.Lines.OrderBy(l => l.LineNumber)
                .Select(l => new DespatchDocumentLine(l.LineNumber, l.ProductCode, l.Description, l.UnitCode, l.Quantity,
                    l.UnitPrice, l.Amount, l.Barcode))
                .ToList(),
            d.DeliveryPostalCode,
            d.BranchId);
    }
}
