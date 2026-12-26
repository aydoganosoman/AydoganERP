using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using Finance.Domain.Events;
using BuildingBlocks.Domain.Common;
using BuildingBlocks.Domain.Interfaces;
using Finance.Domain.Enums;

namespace Finance.Domain.Entities;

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
/// <param name="DeliveryBranchId">The receiver's branch (şube) the delivery address was taken from, if any.</param>
public sealed record DespatchHeader(
    DateTime DespatchDate,
    DateTime ShipmentDate,
    Guid? CustomerId,
    InvoiceParty Party,
    DespatchTransport Transport,
    InvoiceParty? DeliveryAddress = null,
    string? Notes = null,
    string? DeliveryPostalCode = null,
    Guid? DeliveryBranchId = null,
    Guid? WarehouseId = null);

/// <summary>
/// An outgoing e-despatch advice (e-irsaliye): goods leaving the company, sent to GİB through the integrator.
/// It carries quantities; a price is optional and only printed.
/// </summary>
public class Despatch : IBranchEntity, IClassifiedDocument, IEntity
{
    private readonly ConcurrentQueue<IDomainEvent> _domainEvents = new();

    /// <summary>What happened to the despatch since it was loaded; the context turns these into outbox messages on save.</summary>
    [NotMapped]
    public IProducerConsumerCollection<IDomainEvent> DomainEvents => _domainEvents;

    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid BranchId { get; set; }
    public string? DocumentNumber { get; private set; }
    public DespatchStatus Status { get; private set; }
    public Guid? Ettn { get; private set; }
    public DateTime DespatchDate { get; private set; }
    public DateTime ShipmentDate { get; private set; }
    public Guid? CustomerId { get; private set; }
    /// <summary>Optional default warehouse for this despatch's goods lines; null uses the company's default warehouse.</summary>
    public Guid? WarehouseId { get; private set; }
    public InvoiceParty Party { get; private set; } = InvoiceParty.Empty;
    public string? CustomerName { get; private set; }
    public DespatchTransport Transport { get; private set; } = DespatchTransport.Empty;
    public string? DeliveryCity { get; private set; }
    public string? DeliveryDistrict { get; private set; }
    public string? DeliveryAddressLine { get; private set; }

    /// <summary>The receiver's branch the goods go to (sevk yeri); null for the receiver's own address.</summary>
    public Guid? DeliveryBranchId { get; private set; }

    /// <summary>The sales invoice this despatch was billed on; set while that invoice stands.</summary>
    public Guid? InvoiceId { get; private set; }

    /// <summary>Of the delivery address, or of the receiver's address when the goods go there.</summary>
    public string? DeliveryPostalCode { get; private set; }

    public string? Notes { get; private set; }
    public List<DespatchLine> Lines { get; private set; } = new();

    /// <summary>The shared module's category the company files it under; not printed, not sent.</summary>
    public Guid? CategoryId { get; private set; }

    /// <summary>The shared module's folder it is kept in; not printed, not sent.</summary>
    public Guid? FolderId { get; private set; }

    /// <summary>The shared module's tags on it; not printed, not sent.</summary>
    public List<Guid> TagIds { get; private set; } = new();

    /// <summary>Allowed in any status: the classification is the company's own and never reaches GİB.</summary>
    public void Classify(DocumentClassification classification)
    {
        var normalized = classification.Normalized();
        CategoryId = normalized.CategoryId;
        FolderId = normalized.FolderId;
        TagIds = normalized.TagIds!.ToList();
    }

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
        DeliveryBranchId = header.DeliveryBranchId;
        WarehouseId = header.WarehouseId;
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
        if (Lines.Count == 0) problems.Add("İrsaliyede kalem yok.");
        if (!Party.HasValidTaxNumber) problems.Add("Alıcı için 10 haneli VKN ya da 11 haneli TCKN gerekli.");
        if (Party.Name is null) problems.Add("Alıcının adı gerekli.");
        if (Party.City is null || Party.District is null) problems.Add("Alıcının ili ve ilçesi gerekli.");
        if (Party.PkAlias is null) problems.Add("E-irsaliye alıcının e-irsaliye posta kutusuna (PK etiketi) gider; PK etiketi gerekli.");
        // Compared as days in Turkey: in UTC the day changes three hours late.
        if (TurkeyTime.FromUtc(ShipmentDate).Date < TurkeyTime.FromUtc(DespatchDate).Date) problems.Add("Mallar irsaliye tarihinden önce sevk edilemez.");
        if ((DeliveryCity is null) != (DeliveryDistrict is null))
            problems.Add("Teslimat adresinde hem il hem ilçe gerekli.");
        if (DeliveryPostalCode is null || DeliveryPostalCode.Length != 5 || !DeliveryPostalCode.All(char.IsAsciiDigit))
            problems.Add("GİB, malların teslim edileceği yerin 5 haneli posta kodunu istiyor.");

        var transport = Transport;
        if (!transport.HasCarrier && (!transport.HasDriver || transport.VehiclePlate is null))
        {
            problems.Add("Taşıyıcı firmayı ya da şoför ve araç plakasını girin.");
        }

        if (transport.HasCarrier && (transport.CarrierTaxNumber is not { Length: 10 or 11 } number || !number.All(char.IsAsciiDigit)
                                     || transport.CarrierName is null || transport.CarrierCity is null
                                     || transport.CarrierDistrict is null))
        {
            problems.Add("Taşıyıcı için ad, 10 haneli VKN ya da 11 haneli TCKN, il ve ilçe gerekli.");
        }

        if (transport.HasDriver && (transport.DriverName is null || transport.DriverSurname is null
                                    || transport.DriverIdNumber is not { Length: 11 } id || !id.All(char.IsAsciiDigit)))
        {
            problems.Add("Şoför için ad, soyad ve 11 haneli TCKN gerekli.");
        }

        return problems;
    }

    /// <summary>Issues it with a number allocated by the caller, inside the same transaction.</summary>
    public void Issue(string documentNumber)
    {
        EnsureDraft();
        Guard.Against(string.IsNullOrWhiteSpace(documentNumber), "Belge numarası gerekli.");
        var problems = GetIssueProblems();
        if (problems.Count > 0)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        DocumentNumber = documentNumber.Trim();
        Ettn = Guid.NewGuid();
        Status = DespatchStatus.Issued;
        _domainEvents.Enqueue(new DespatchIssued(this));
    }

    /// <summary>Records the invoice it was billed on. Only an issued despatch is billed, and only once.</summary>
    public void MarkInvoiced(Guid invoiceId)
    {
        Guard.Against(Status != DespatchStatus.Issued, $"{Label} kesilmemiş; yalnızca kesilmiş irsaliye faturalandırılır.");
        Guard.Against(InvoiceId.HasValue, $"{Label} zaten faturalandırılmış.");
        Guard.Against(invoiceId == Guid.Empty, "Fatura gerekli.");
        InvoiceId = invoiceId;
    }

    /// <summary>Frees it to be billed again, when its invoice is cancelled.</summary>
    public void ClearInvoice() => InvoiceId = null;

    private string Label => DocumentNumber is null ? "Taslak irsaliye" : $"{DocumentNumber} numaralı irsaliye";

    /// <summary>
    /// GİB has no cancellation for an e-despatch: a draft is deleted, an issued one is answered by its receiver.
    /// </summary>
    public void EnsureCanDelete() =>
        Guard.Against(Status != DespatchStatus.Draft, "Düzenlenmiş bir e-irsaliye silinemez; GİB'de e-irsaliye iptali yok.");

    private void EnsureDraft() =>
        Guard.Against(Status != DespatchStatus.Draft, "Yalnızca taslak irsaliye değiştirilebilir.");
}

public sealed record DespatchLineData(
    Guid? ProductId,
    string Description,
    decimal Quantity,
    string? UnitCode = null,
    string? ProductCode = null,
    decimal? UnitPrice = null,
    string? Barcode = null,
    Guid? WarehouseId = null);

/// <summary>Carries its own tenant and company so row-level security can isolate it like its despatch.</summary>
public class DespatchLine : ICompanyEntity
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid DespatchId { get; private set; }
    public int LineNumber { get; private set; }
    public Guid? ProductId { get; private set; }
    /// <summary>Optional per-line warehouse override; null falls back to the despatch's warehouse.</summary>
    public Guid? WarehouseId { get; private set; }
    public string? ProductCode { get; private set; }
    public string? Barcode { get; private set; }
    public string Description { get; private set; } = null!;
    public string UnitCode { get; private set; } = InvoiceLine.DefaultUnitCode;
    public decimal Quantity { get; private set; }
    public decimal? UnitPrice { get; private set; }

    /// <summary>Quantity times price, when a price is given.</summary>
    public decimal? Amount => UnitPrice is { } price ? Math.Round(Quantity * price, 2, MidpointRounding.AwayFromZero) : null;

    private DespatchLine() { }

    internal DespatchLine(Guid id, Guid despatchId, int lineNumber, DespatchLineData data)
    {
        Guard.Against(string.IsNullOrWhiteSpace(data.Description), "Kalem açıklaması gerekli.");
        Guard.Against(data.Quantity <= 0, "Miktar pozitif olmalı.");
        Guard.Against(data.UnitPrice < 0, "Birim fiyat negatif olamaz.");

        Id = id;
        DespatchId = despatchId;
        LineNumber = lineNumber;
        ProductId = data.ProductId;
        WarehouseId = data.WarehouseId;
        ProductCode = string.IsNullOrWhiteSpace(data.ProductCode) ? null : data.ProductCode.Trim();
        Barcode = string.IsNullOrWhiteSpace(data.Barcode) ? null : data.Barcode.Trim();
        Description = data.Description.Trim();
        UnitCode = string.IsNullOrWhiteSpace(data.UnitCode) ? InvoiceLine.DefaultUnitCode : data.UnitCode.Trim().ToUpperInvariant();
        Quantity = data.Quantity;
        UnitPrice = data.UnitPrice;
    }
}
