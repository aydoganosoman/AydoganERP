using System.Globalization;
using System.Xml.Linq;
using EInvoice.Abstractions;
using Finance.Contracts;
using TenantManagement.Contracts;
using static EInvoice.Ubl.UblInvoiceWriter;

namespace EInvoice.Ubl;

/// <summary>
/// Writes an e-despatch advice (e-irsaliye) as UBL-TR 1.2: profile TEMELIRSALIYE, type SEVK. Elements follow the
/// order of the UBL 2.1 DespatchAdvice schema; GİB rejects a document whose elements are out of order.
/// </summary>
public static class UblDespatchWriter
{
    public static readonly XNamespace DespatchAdvice = "urn:oasis:names:specification:ubl:schema:xsd:DespatchAdvice-2";

    private static readonly TimeSpan TurkeyOffset = TimeSpan.FromHours(3);
    private const string Country = "Türkiye";

    public static XElement Write(DespatchDocument document, SellerParty seller)
    {
        var sellerTaxNumber = RequireSeller(seller);
        RequireTransport(document.Transport);
        var issued = document.IssueDateUtc + TurkeyOffset;
        var shipped = document.ShipmentDateUtc + TurkeyOffset;
        var receiver = document.Receiver;
        var lines = document.Lines.OrderBy(l => l.LineNumber).ToList();

        return new XElement(DespatchAdvice + "DespatchAdvice",
            new XAttribute(XNamespace.Xmlns + "cac", Cac),
            new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
            Basic("UBLVersionID", "2.1"),
            Basic("CustomizationID", "TR1.2.1"),
            Basic("ProfileID", "TEMELIRSALIYE"),
            Basic("ID", document.DocumentNumber),
            Basic("CopyIndicator", "false"),
            Basic("UUID", document.Ettn.ToString()),
            Basic("IssueDate", Date(issued)),
            Basic("IssueTime", Time(issued)),
            Basic("DespatchAdviceTypeCode", "SEVK"),
            string.IsNullOrWhiteSpace(document.Notes) ? null : Basic("Note", document.Notes.Trim()),
            Basic("LineCountNumeric", lines.Count.ToString(CultureInfo.InvariantCulture)),
            Signature(sellerTaxNumber, seller),
            new XElement(Cac + "DespatchSupplierParty",
                Party(sellerTaxNumber, seller.Name, seller.TaxOffice, Country, seller.City!, seller.District!,
                    seller.AddressLine, seller.Email, seller.Phone, seller.Website,
                    Identification("MERSISNO", seller.MersisNo), Identification("TICARETSICILNO", seller.TradeRegisterNo)),
                new XElement(Cac + "DespatchContact", Basic("Name", seller.Name))),
            new XElement(Cac + "DeliveryCustomerParty",
                Party(receiver.TaxNumber, receiver.Name, receiver.TaxOffice, receiver.Country, receiver.City, receiver.District,
                    receiver.AddressLine, receiver.Email, receiver.Phone, null)),
            Shipment(document, shipped),
            lines.Select(Line));
    }

    /// <summary>GİB wants a carrier company, or a driver with the plate; Finance checks it, this keeps a bad one out.</summary>
    private static void RequireTransport(DespatchDocumentTransport transport)
    {
        var carrier = transport.CarrierTaxNumber is not null && transport.CarrierName is not null
                      && transport.CarrierCity is not null && transport.CarrierDistrict is not null;
        var driver = transport.DriverName is not null && transport.DriverSurname is not null
                     && transport.DriverIdNumber is not null && transport.VehiclePlate is not null;
        if (!carrier && !driver)
        {
            throw new IntegratorRejectedException("E-irsaliyede taşıyıcı firma ya da şoför ve araç plakası gerekli.");
        }
    }

    private static XElement Shipment(DespatchDocument document, DateTime shipped)
    {
        var transport = document.Transport;
        var delivery = document.DeliveryAddress;
        var hasDriver = transport.DriverName is not null;
        var hasPlate = transport.VehiclePlate is not null;

        // The goods' value, printed when every line carries a price.
        var priced = document.Lines.Count > 0 && document.Lines.All(l => l.Amount.HasValue);

        return new XElement(Cac + "Shipment",
            Basic("ID", "1"),
            priced
                ? new XElement(Cac + "GoodsItem", Amount("ValueAmount", document.Lines.Sum(l => l.Amount!.Value), "TRY"))
                : null,
            hasDriver || hasPlate
                ? new XElement(Cac + "ShipmentStage",
                    hasPlate
                        ? new XElement(Cac + "TransportMeans",
                            new XElement(Cac + "RoadTransport",
                                new XElement(Cbc + "LicensePlateID", new XAttribute("schemeID", "PLAKA"), transport.VehiclePlate)))
                        : null,
                    hasDriver
                        ? new XElement(Cac + "DriverPerson",
                            Basic("FirstName", transport.DriverName!),
                            Basic("FamilyName", transport.DriverSurname ?? ""),
                            Basic("Title", "Şoför"),
                            Basic("NationalityID", transport.DriverIdNumber ?? ""))
                        : null)
                : null,
            new XElement(Cac + "Delivery",
                new XElement(Cac + "DeliveryAddress",
                    string.IsNullOrWhiteSpace(delivery.AddressLine) ? null : Basic("StreetName", delivery.AddressLine.Trim()),
                    Basic("CitySubdivisionName", delivery.District),
                    Basic("CityName", delivery.City),
                    // GİB's schematron requires it on every e-despatch.
                    string.IsNullOrWhiteSpace(document.DeliveryPostalCode) ? null : Basic("PostalZone", document.DeliveryPostalCode.Trim()),
                    new XElement(Cac + "Country", Basic("Name", delivery.Country))),
                transport.CarrierTaxNumber is { } carrierNumber
                    ? new XElement(Cac + "CarrierParty",
                        Identification(carrierNumber.Length == 11 ? "TCKN" : "VKN", carrierNumber),
                        new XElement(Cac + "PartyName", Basic("Name", transport.CarrierName ?? "")),
                        Address(null, transport.CarrierDistrict ?? "", transport.CarrierCity ?? "", Country))
                    : null,
                new XElement(Cac + "Despatch",
                    Basic("ActualDespatchDate", Date(shipped)),
                    Basic("ActualDespatchTime", Time(shipped)))),
            transport.TrailerPlate is { } trailer
                ? new XElement(Cac + "TransportHandlingUnit",
                    new XElement(Cac + "TransportEquipment",
                        new XElement(Cbc + "ID", new XAttribute("schemeID", "DORSEPLAKA"), trailer)))
                : null);
    }

    private static XElement Line(DespatchDocumentLine line) =>
        new(Cac + "DespatchLine",
            Basic("ID", line.LineNumber.ToString(CultureInfo.InvariantCulture)),
            new XElement(Cbc + "DeliveredQuantity", new XAttribute("unitCode", line.UnitCode), Number(line.Quantity)),
            new XElement(Cac + "OrderLineReference", Basic("LineID", line.LineNumber.ToString(CultureInfo.InvariantCulture))),
            new XElement(Cac + "Item",
                Basic("Name", line.Description),
                string.IsNullOrWhiteSpace(line.ProductCode)
                    ? null
                    : new XElement(Cac + "SellersItemIdentification", Basic("ID", line.ProductCode.Trim())),
                string.IsNullOrWhiteSpace(line.Barcode)
                    ? null
                    : new XElement(Cac + "StandardItemIdentification", Basic("ID", line.Barcode.Trim()))));

    private static string Time(DateTime value) => value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
}
