namespace Finance.Contracts;

/// <summary>Who carries the goods: a carrier company, or a driver with the vehicle's plate.</summary>
public record DespatchDocumentTransport(
    string? CarrierTaxNumber,
    string? CarrierName,
    string? DriverName,
    string? DriverSurname,
    string? DriverIdNumber,
    string? VehiclePlate,
    string? TrailerPlate,
    string? CarrierCity,
    string? CarrierDistrict);

public record DespatchDocumentLine(
    int LineNumber,
    string? ProductCode,
    string Description,
    string UnitCode,
    decimal Quantity,
    decimal? UnitPrice,
    decimal? Amount,
    string? Barcode = null);

/// <summary>
/// An issued e-despatch advice (e-irsaliye) as the integrators need it. Times are UTC; GİB prints them in
/// Turkey's time.
/// </summary>
/// <param name="ShipmentDateUtc">When the goods actually leave (fiili sevk zamanı).</param>
/// <param name="DeliveryAddress">Where the goods go; the receiver's own address when none was given.</param>
public record DespatchDocument(
    Guid DespatchId,
    string DocumentNumber,
    Guid Ettn,
    DateTime IssueDateUtc,
    DateTime ShipmentDateUtc,
    InvoiceDocumentParty Receiver,
    InvoiceDocumentParty DeliveryAddress,
    DespatchDocumentTransport Transport,
    string? Notes,
    IReadOnlyList<DespatchDocumentLine> Lines,
    string? DeliveryPostalCode = null,
    Guid BranchId = default);

/// <summary>Read access to issued despatch advices for the module that sends them. Runs under the current company.</summary>
public interface IDespatchDocumentReader
{
    /// <summary>The despatch when it is an issued one of the current company, otherwise null.</summary>
    Task<DespatchDocument?> GetIssuedAsync(Guid despatchId, CancellationToken cancellationToken = default);
}
