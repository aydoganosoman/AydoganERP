using BuildingBlocks.Domain.Common;
using Finance.Domain.Entities;
using Shared.Domain.Entities;
using Finance.Domain.Enums;
using Shared.Domain.Enums;

namespace AydoganERP.Tests;

public class DocumentClassificationDomainTests
{
    private static Invoice Draft() =>
        Invoice.Create(
            InvoiceType.Outgoing,
            new InvoiceHeader(
                new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc),
                null,
                new InvoiceParty("1234567890", "Alıcı A.Ş.", "Kadıköy", null, "İstanbul", "Kadıköy", null, null, null, null),
                EDocumentType.EArchive
            )
        );

    [Fact]
    public void Classify_DropsEmptyAndRepeatedTags_AndEmptyIds()
    {
        var invoice = Draft();
        var tag = Guid.NewGuid();

        invoice.Classify(new DocumentClassification(Guid.Empty, Guid.Empty, [tag, Guid.Empty, tag]));

        Assert.Null(invoice.CategoryId);
        Assert.Null(invoice.FolderId);
        Assert.Equal([tag], invoice.TagIds);
    }

    [Fact]
    public void Classify_RefusesTooManyTags()
    {
        var tags = Enumerable.Range(0, DocumentClassification.MaxTags + 1).Select(_ => Guid.NewGuid()).ToList();

        Assert.Throws<DomainException>(() => Draft().Classify(new DocumentClassification(null, null, tags)));
    }

    [Fact]
    public void Classify_WorksOnACancelledInvoice()
    {
        var invoice = Draft();
        invoice.Cancel();
        var category = Guid.NewGuid();

        invoice.Classify(new DocumentClassification(category));

        Assert.Equal(category, invoice.CategoryId);
    }

    [Fact]
    public void Reclassify_ChangesOnlyWhatIsAsked()
    {
        var invoice = Draft();
        var (category, folder, keep, drop, add) = (
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        invoice.Classify(new DocumentClassification(category, folder, [keep, drop]));

        invoice.Reclassify(false, null, true, null, [add, keep], [drop]);

        Assert.Equal(category, invoice.CategoryId);
        Assert.Null(invoice.FolderId);
        Assert.Equal([keep, add], invoice.TagIds);
    }

    [Theory]
    [InlineData(UsageArea.None, UsageArea.Document, true)]
    [InlineData(UsageArea.Document, UsageArea.Document, true)]
    [InlineData(UsageArea.Customer | UsageArea.Document, UsageArea.Document, true)]
    [InlineData(UsageArea.Stock, UsageArea.Document, false)]
    [InlineData(UsageArea.Customer | UsageArea.Stock, UsageArea.Document, false)]
    public void UsageArea_UnmarkedIsEverywhere(UsageArea marked, UsageArea usage, bool offered) =>
        Assert.Equal(offered, UsageAreas.Covers(marked, usage));

    [Fact]
    public void Group_RefusesAnUnknownUsageArea() =>
        Assert.Throws<ArgumentException>(() => new Group(Guid.NewGuid(), "Grup", null, (UsageArea)64));
}
