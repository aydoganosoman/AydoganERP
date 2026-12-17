using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;

namespace Finance.Domain.Entities;

public enum DespatchStatus
{
    Draft = 0,
    Issued = 1
}

/// <summary>
/// Who carries the goods. GİB wants either a carrier company (kargo / nakliye firması) or a driver and a plate.
/// </summary>
public sealed record DespatchTransport(
    string? CarrierTaxNumber = null,
    string? CarrierName = null,
    string? DriverName = null,
    string? DriverSurname = null,
    string? DriverIdNumber = null,
    string? VehiclePlate = null,
    string? TrailerPlate = null,
    string? CarrierCity = null,
    string? CarrierDistrict = null)
{
    public static DespatchTransport Empty => new();

    public bool HasCarrier => CarrierTaxNumber is not null || CarrierName is not null || CarrierCity is not null;

    public bool HasDriver => DriverName is not null || DriverSurname is not null || DriverIdNumber is not null;

    public DespatchTransport Normalized() => new(
        Clean(CarrierTaxNumber), Clean(CarrierName), Clean(DriverName), Clean(DriverSurname), Clean(DriverIdNumber),
        Plate(VehiclePlate), Plate(TrailerPlate), Clean(CarrierCity), Clean(CarrierDistrict));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Plates are kept as GİB prints them: upper case, no spaces ("34ABC123").</summary>
    private static string? Plate(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
}

/// <summary>The editable header of a despatch advice (e-irsaliye).</summary>
/// <param name="DespatchDate">When the document is written.</param>
/// <param name="ShipmentDate">When the goods actually leave (fiili sevk tarihi).</param>
/// <param name="DeliveryAddress">Where the goods go when it is not the receiver's own address.</param>
/// <param name="DeliveryPostalCode">The postal code of where the goods go; GİB requires one on every e-despatch.</param>
public sealed record DespatchHeader(
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    InvoiceParty Party,
    DespatchTransport Transport,
    InvoiceParty? DeliveryAddress = null,
    string? Notes = null,
    string? DeliveryPostalCode = null);

/// <summary>
/// An outgoing e-despatch advice (e-irsaliye): goods leaving the company, sent to GİB through the integrator.
/// It carries quantities; a price is optional and only printed.
/// </summary>
public class Despatch : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public string? DocumentNumber { get; private set; }
    public DespatchStatus Status { get; private set; }
    public Guid? Ettn { get; private set; }
    public DateTime DespatchDate { get; private set; }
    public DateTime ShipmentDate { get; private set; }
    public Guid? CustomerId { get; private set; }
    public InvoiceParty Party { get; private set; } = InvoiceParty.Empty;
    public string? CustomerName { get; private set; }
    public DespatchTransport Transport { get; private set; } = DespatchTransport.Empty;
    public string? DeliveryCity { get; private set; }
    public string? DeliveryDistrict { get; private set; }
    public string? DeliveryAddressLine { get; private set; }

    /// <summary>Of the delivery address, or of the receiver's address when the goods go there.</summary>
    public string? DeliveryPostalCode { get; private set; }

    public string? Notes { get; private set; }
    public List<DespatchLine> Lines { get; private set; } = new();

    private Despatch() { }

    public static Despatch Create(DespatchHeader header)
    {
        var despatch = new Despatch { Id = Guid.NewGuid(), Status = DespatchStatus.Draft };
        despatch.ApplyHeader(header);
        return despatch;
    }

    public void UpdateHeader(DespatchHeader header)
    {
        EnsureDraft();
        ApplyHeader(header);
    }

    private void ApplyHeader(DespatchHeader header)
    {
        var party = header.Party.Normalized();
        DespatchDate = ToUtc(header.DespatchDate);
        ShipmentDate = ToUtc(header.ShipmentDate);
        CustomerId = header.CustomerId;
        Party = party;
        CustomerName = party.Name;
        Transport = header.Transport.Normalized();
        var delivery = header.DeliveryAddress?.Normalized();
        DeliveryCity = delivery?.City;
        DeliveryDistrict = delivery?.District;
        DeliveryAddressLine = delivery?.AddressLine;
        DeliveryPostalCode = string.IsNullOrWhiteSpace(header.DeliveryPostalCode) ? null : header.DeliveryPostalCode.Trim();
        Notes = string.IsNullOrWhiteSpace(header.Notes) ? null : header.Notes.Trim();
    }

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    public void ReplaceLines(IEnumerable<DespatchLineData> lines)
    {
        EnsureDraft();
        Lines.Clear();
        foreach (var data in lines)
        {
            Lines.Add(new DespatchLine(Guid.NewGuid(), Id, Lines.Count + 1, data));
        }
    }

    /// <summary>What keeps it from being issued: the GİB rules the integrator would otherwise reject it for.</summary>
    public IReadOnlyList<string> GetIssueProblems()
    {
        var problems = new List<string>();
        if (Lines.Count == 0) problems.Add("The despatch has no lines.");
        if (!Party.HasValidTaxNumber) problems.Add("The receiver needs a 10-digit VKN or an 11-digit TCKN.");
        if (Party.Name is null) problems.Add("The receiver needs a name.");
        if (Party.City is null || Party.District is null) problems.Add("The receiver's city and district are required.");
        if (Party.PkAlias is null) problems.Add("An e-despatch goes to the receiver's e-despatch mailbox (PK alias), which is required.");
        if (ShipmentDate < DespatchDate.Date) problems.Add("The goods cannot leave before the despatch date.");
        if ((DeliveryCity is null) != (DeliveryDistrict is null))
            problems.Add("A delivery address needs both its city and district.");
        if (DeliveryPostalCode is null || DeliveryPostalCode.Length != 5 || !DeliveryPostalCode.All(char.IsAsciiDigit))
            problems.Add("GİB requires the 5-digit postal code of where the goods are delivered.");

        var transport = Transport;
        if (!transport.HasCarrier && (!transport.HasDriver || transport.VehiclePlate is null))
        {
            problems.Add("Give either the carrier company or the driver and the vehicle plate.");
        }

        if (transport.HasCarrier && (transport.CarrierTaxNumber is not { Length: 10 or 11 } number || !number.All(char.IsAsciiDigit)
                                     || transport.CarrierName is null || transport.CarrierCity is null
                                     || transport.CarrierDistrict is null))
        {
            problems.Add("The carrier needs a name, a 10-digit VKN or an 11-digit TCKN, and its city and district.");
        }

        if (transport.HasDriver && (transport.DriverName is null || transport.DriverSurname is null
                                    || transport.DriverIdNumber is not { Length: 11 } id || !id.All(char.IsAsciiDigit)))
        {
            problems.Add("The driver needs a name, a surname and an 11-digit TCKN.");
        }

        return problems;
    }

    /// <summary>Issues it with a number allocated by the caller, inside the same transaction.</summary>
    public void Issue(string documentNumber)
    {
        EnsureDraft();
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Document number is required.");
        var problems = GetIssueProblems();
        if (problems.Count > 0)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        DocumentNumber = documentNumber.Trim();
        Ettn = Guid.NewGuid();
        Status = DespatchStatus.Issued;
    }

    /// <summary>
    /// GİB has no cancellation for an e-despatch: a draft is deleted, an issued one is answered by its receiver.
    /// </summary>
    public void EnsureCanDelete() =>
        Guard.Against(Status != DespatchStatus.Draft, "An issued e-despatch cannot be deleted; GİB has no cancellation for it.");

    private void EnsureDraft() =>
        Guard.Against(Status != DespatchStatus.Draft, "Only a draft despatch can be changed.");
}

public sealed record DespatchLineData(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    string? UnitCode = null,
    string? ProductCode = null,
    decimal? UnitPrice = null);

/// <summary>Carries its own tenant and company so row-level security can isolate it like its despatch.</summary>
public class DespatchLine : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid DespatchId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid? ProductId { get; private set; }
    public string? ProductCode { get; private set; }
    public string Description { get; private set; } = null!;
    public string UnitCode { get; private set; } = InvoiceLine.DefaultUnitCode;
    public decimal Quantity { get; private set; }
    public decimal? UnitPrice { get; private set; }

    /// <summary>Quantity times price, when a price is given.</summary>
    public decimal? Amount => UnitPrice is { } price ? Math.Round(Quantity * price, 2, MidpointRounding.AwayFromZero) : null;

    private DespatchLine() { }

    internal DespatchLine(Guid id, Guid despatchId, int lineNumber, DespatchLineData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Description), "Line description is required.");
        Guard.Against(data.Quantity <= 0, "Quantity must be positive.");
        Guard.Against(data.UnitPrice < 0, "Unit price cannot be negative.");

        Id = id;
        DespatchId = despatchId;
        LineNumber = lineNumber;
        ProductId = data.ProductId;
        ProductCode = string.IsNullOrWhiteSpace(data.ProductCode) ? null : data.ProductCode.Trim();
        Description = data.Description.Trim();
        UnitCode = string.IsNullOrWhiteSpace(data.UnitCode) ? InvoiceLine.DefaultUnitCode : data.UnitCode.Trim().ToUpperInvariant();
        Quantity = data.Quantity;
        UnitPrice = data.UnitPrice;
    }
}
