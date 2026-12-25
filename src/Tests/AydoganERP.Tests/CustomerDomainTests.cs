using BuildingBlocks.Domain.Common;
using Customers.Domain.Entities;
using Customers.Domain.ValueObjects;
using Customers.Domain.Enums;

namespace AydoganERP.Tests;

public class CustomerDomainTests
{
    private const string DefaultPk = "urn:mail:defaultpk@firma.com.tr";
    private const string OtherPk = "urn:mail:faturapk@firma.com.tr";

    private static Customer Create(Address? address = null) =>
        new(
            Guid.NewGuid(),
            "cri-1",
            "Firma A.Ş.",
            null,
            null,
            CustomerType.Customer,
            PartyType.Entity,
            TaxInfo.Empty,
            ContactInfo.Empty,
            address ?? Address.Empty
        );

    [Fact]
    public void Aliases_AreStored_WithOneDefaultPerKind()
    {
        var customer = Create();

        customer.SetEInvoiceAliases(
            [
                new EInvoiceAliasData($"  {DefaultPk} ", EInvoiceDocumentKind.EInvoice, true),
                new EInvoiceAliasData(OtherPk, EInvoiceDocumentKind.EInvoice, false),
                new EInvoiceAliasData(DefaultPk, EInvoiceDocumentKind.EDespatch, true),
            ]
        );

        Assert.Equal(3, customer.EInvoiceAliases.Count);
        Assert.Equal(DefaultPk, customer.EInvoiceAliases[0].Alias);
        Assert.All(customer.EInvoiceAliases, a => Assert.Equal(customer.Id, a.CustomerId));
    }

    [Theory]
    [InlineData(DefaultPk, DefaultPk)]
    [InlineData(DefaultPk, "URN:MAIL:DEFAULTPK@FIRMA.COM.TR")]
    public void Alias_CannotRepeatForTheSameKind(string first, string second)
    {
        var customer = Create();

        var error = Assert.Throws<DomainException>(
            () =>
                customer.SetEInvoiceAliases(
                    [
                        new EInvoiceAliasData(first, EInvoiceDocumentKind.EInvoice, false),
                        new EInvoiceAliasData(second, EInvoiceDocumentKind.EInvoice, false),
                    ]
                )
        );
        Assert.Contains("birden fazla", error.Message);
        Assert.Empty(customer.EInvoiceAliases);
    }

    [Fact]
    public void Kind_CannotHaveTwoDefaults()
    {
        var customer = Create();

        Assert.Throws<DomainException>(
            () =>
                customer.SetEInvoiceAliases(
                    [
                        new EInvoiceAliasData(DefaultPk, EInvoiceDocumentKind.EInvoice, true),
                        new EInvoiceAliasData(OtherPk, EInvoiceDocumentKind.EInvoice, true),
                    ]
                )
        );
    }

    [Fact]
    public void EmptyAlias_OrUnknownKind_IsRejected()
    {
        var customer = Create();

        Assert.Throws<DomainException>(
            () => customer.SetEInvoiceAliases([new EInvoiceAliasData(" ", EInvoiceDocumentKind.EInvoice, false)])
        );
        Assert.Throws<DomainException>(
            () => customer.SetEInvoiceAliases([new EInvoiceAliasData(DefaultPk, (EInvoiceDocumentKind)9, false)])
        );
    }

    [Fact]
    public void SettingAliasesAgain_KeepsListedRows_AndRemovesOthers()
    {
        var customer = Create();
        customer.SetEInvoiceAliases(
            [
                new EInvoiceAliasData(DefaultPk, EInvoiceDocumentKind.EInvoice, true),
                new EInvoiceAliasData(OtherPk, EInvoiceDocumentKind.EInvoice, false),
            ]
        );
        var kept = customer.EInvoiceAliases.Single(a => a.Alias == OtherPk);

        customer.SetEInvoiceAliases([new EInvoiceAliasData(OtherPk, EInvoiceDocumentKind.EInvoice, true)]);

        var alias = Assert.Single(customer.EInvoiceAliases);
        Assert.Same(kept, alias);
        Assert.True(alias.IsDefault);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0, 365)]
    [InlineData(30, 60)]
    public void DueDays_WithinRange_AreStored(int? sales, int? purchase)
    {
        var customer = Create();

        customer.SetDueDays(sales, purchase);

        Assert.Equal(sales, customer.SalesDueDays);
        Assert.Equal(purchase, customer.PurchaseDueDays);
    }

    [Theory]
    [InlineData(-1, null)]
    [InlineData(366, null)]
    [InlineData(null, -1)]
    [InlineData(null, 366)]
    public void DueDays_OutOfRange_AreRejected(int? sales, int? purchase)
    {
        Assert.Throws<DomainException>(() => Create().SetDueDays(sales, purchase));
    }

    [Theory]
    [InlineData("3400")]
    [InlineData("340000")]
    [InlineData("34A00")]
    public void PostalCode_MustBeFiveDigits(string postalCode)
    {
        var address = new Address(null, null, null, PostalCode: postalCode);

        Assert.Throws<DomainException>(() => Create(address));
        Assert.Throws<DomainException>(
            () => new CustomerBranch(Guid.NewGuid(), Guid.NewGuid(), "Şube", ContactInfo.Empty, address)
        );
    }

    [Fact]
    public void DetailedAddress_IsTrimmed()
    {
        var customer = Create(new Address(null, null, " Merkez ", " Moda Mah. ", " Bahariye Cad. ", " 12 ", " ", " 34710 "));

        Assert.Equal("Merkez", customer.Address.Line);
        Assert.Equal("Moda Mah.", customer.Address.Neighborhood);
        Assert.Equal("Bahariye Cad.", customer.Address.Street);
        Assert.Equal("12", customer.Address.BuildingNumber);
        Assert.Null(customer.Address.DoorNumber);
        Assert.Equal("34710", customer.Address.PostalCode);
    }

    [Fact]
    public void Note_KeepsAuthor_WhenEdited()
    {
        var created = new DateTime(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc);
        var note = new CustomerNote(Guid.NewGuid(), Guid.NewGuid(), created, "İlk", "ali@firma.com", created);

        note.Update(created.AddDays(1), "Düzeltildi");

        Assert.Equal("ali@firma.com", note.CreatedBy);
        Assert.Equal(created, note.CreatedAt);
        Assert.Equal("Düzeltildi", note.Note);
    }

    [Fact]
    public void EmptyCategoryIds_AreStoredAsNull()
    {
        var customer = Create();
        var category = Guid.NewGuid();

        customer.SetCategories(category, Guid.Empty, null);

        Assert.Equal(category, customer.CategoryId1);
        Assert.Null(customer.CategoryId2);
        Assert.Null(customer.CategoryId3);
    }
}
