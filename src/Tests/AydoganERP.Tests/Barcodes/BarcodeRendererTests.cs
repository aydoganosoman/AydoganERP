using System.Xml.Linq;
using Inventory.Barcodes;
using Inventory.Barcodes.Enums;

namespace AydoganERP.Tests.Barcodes;

public class BarcodeRendererTests
{
    public static TheoryData<BarcodeType, string> Samples =>
        new()
        {
            { BarcodeType.Ean13, "4006381333931" },
            { BarcodeType.Ean8, "96385074" },
            { BarcodeType.UpcA, "036000291452" },
            { BarcodeType.Itf14, "15400141288763" },
            { BarcodeType.Code128, "Hello & <World> 12345" },
            { BarcodeType.Code39, "CODE-39 $/+%" },
            { BarcodeType.QrCode, "https://example.com/ürün?id=1&x=2" },
            { BarcodeType.DataMatrix, "SKU-0001" },
        };

    [Theory]
    [MemberData(nameof(Samples))]
    public void Every_type_renders_well_formed_svg(BarcodeType type, string value)
    {
        var svg = BarcodeRenderer.RenderSvg(type, value);

        Assert.False(string.IsNullOrWhiteSpace(svg));
        var doc = XDocument.Parse(svg);
        Assert.Equal("svg", doc.Root!.Name.LocalName);
        Assert.NotEmpty(doc.Descendants());
    }

    [Theory]
    [MemberData(nameof(Samples))]
    public void Generated_values_render(BarcodeType type, string _)
    {
        var value = BarcodeGenerator.Next(type, null, 123);
        XDocument.Parse(BarcodeRenderer.RenderSvg(type, value));
    }

    [Fact]
    public void Human_readable_text_is_optional_and_escaped()
    {
        var with = XDocument.Parse(BarcodeRenderer.RenderSvg(BarcodeType.Code128, "A&B<1>"));
        Assert.Contains(with.Descendants().Where(e => e.Name.LocalName == "text"), e => e.Value == "A&B<1>");

        var without = XDocument.Parse(
            BarcodeRenderer.RenderSvg(BarcodeType.Code128, "A&B<1>", new BarcodeRenderOptions(ShowText: false))
        );
        Assert.DoesNotContain(without.Descendants(), e => e.Name.LocalName == "text");
    }

    [Fact]
    public void Ean13_text_is_split_into_groups()
    {
        var doc = XDocument.Parse(BarcodeRenderer.RenderSvg(BarcodeType.Ean13, "4006381333931"));
        var texts = doc.Descendants().Where(e => e.Name.LocalName == "text").Select(e => e.Value).ToArray();
        Assert.Equal(["4", "006381", "333931"], texts);
    }

    [Fact]
    public void Invalid_values_are_not_rendered()
    {
        Assert.Throws<ArgumentException>(() => BarcodeRenderer.RenderSvg(BarcodeType.Ean13, "4006381333932"));
        Assert.Throws<ArgumentException>(() => BarcodeRenderer.RenderSvg(BarcodeType.QrCode, ""));
    }

    [Fact]
    public void Wider_modules_make_wider_images()
    {
        static int Width(int mw) =>
            int.Parse(
                XDocument.Parse(BarcodeRenderer.RenderSvg(BarcodeType.Ean8, "96385074", new BarcodeRenderOptions(ModuleWidth: mw)))
                    .Root!.Attribute("width")!.Value
            );
        Assert.True(Width(3) > Width(2));
    }
}
