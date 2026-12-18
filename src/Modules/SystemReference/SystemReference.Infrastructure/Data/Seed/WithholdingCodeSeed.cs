using SystemReference.Domain.Entities;

namespace SystemReference.Infrastructure.Data.Seed;

/// <summary>
/// GİB's withholding (tevkifat) codes with their rates (UBL-TR Kod Listeleri V1.43, July 2026): 601-627 withhold part of
/// the VAT, 801-825 all of it. Names of 601-627 are taken from their 801-825 twins, where the guide spells them correctly.
/// </summary>
public static class WithholdingCodeSeed
{
    private static readonly (string Code, string Name, decimal RatePercent)[] Codes =
    [
        ("601", "Yapım İşleri ile Bu İşlerle Birlikte İfa Edilen Mühendislik-Mimarlık ve Etüt-Proje Hizmetleri", 40m),
        ("602", "Etüt, Plan-Proje, Danışmanlık, Denetim ve Benzeri Hizmetler", 90m),
        ("603", "Makine, Teçhizat, Demirbaş ve Taşıtlara Ait Tadil, Bakım ve Onarım Hizmetleri", 70m),
        ("604", "Yemek Servis Hizmeti", 50m),
        ("605", "Organizasyon Hizmeti", 50m),
        ("606", "İşgücü Temin Hizmetleri", 90m),
        ("607", "Özel Güvenlik Hizmeti", 90m),
        ("608", "Yapı Denetim Hizmetleri", 90m),
        ("609", "Fason Olarak Yaptırılan Tekstil ve Konfeksiyon İşleri, Çanta ve Ayakkabı Dikim İşleri ve Bu İşlere Aracılık Hizmetleri", 70m),
        ("610", "Turistik Mağazalara Verilen Müşteri Bulma/ Götürme Hizmetleri", 90m),
        ("611", "Spor Kulüplerinin Yayın, Reklâm ve İsim Hakkı Gelirlerine Konu İşlemleri", 90m),
        ("612", "Temizlik Hizmeti", 90m),
        ("613", "Çevre ve Bahçe Bakım Hizmetleri", 90m),
        ("614", "Servis Taşımacılığı Hizmeti", 50m),
        ("615", "Her Türlü Baskı ve Basım Hizmetleri", 70m),
        ("616", "Diğer Hizmetler", 50m),
        ("617", "Hurda Metalden Elde Edilen Külçe Teslimleri", 70m),
        ("618", "Hurda Metalden Elde Edilenler Dışındaki Bakır, Çinko, Demir Çelik, Alüminyum ve Kurşun Külçe Teslimi", 70m),
        ("619", "Bakır, Çinko, Alüminyum ve Kurşun Ürünlerinin Teslimi", 70m),
        ("620", "İstisnadan Vazgeçenlerin Hurda ve Atık Teslimi", 70m),
        ("621", "Metal, Plastik, Lastik, Kauçuk, Kâğıt ve Cam Hurda ve Atıklardan Elde Edilen Hammadde Teslimi", 90m),
        ("622", "Pamuk, Tiftik, Yün ve Yapağı İle Ham Post ve Deri Teslimleri", 90m),
        ("623", "Ağaç ve Orman Ürünleri Teslimi", 50m),
        ("624", "Yük Taşımacılığı Hizmeti", 20m),
        ("625", "Ticari Reklam Hizmetleri", 30m),
        ("626", "Diğer Teslimler", 20m),
        ("627", "Demir-Çelik Ürünlerinin Teslimi", 50m),
        ("801", "Yapım İşleri ile Bu İşlerle Birlikte İfa Edilen Mühendislik-Mimarlık ve Etüt-Proje Hizmetleri", 100m),
        ("802", "Etüt, Plan-Proje, Danışmanlık, Denetim ve Benzeri Hizmetler", 100m),
        ("803", "Makine, Teçhizat, Demirbaş ve Taşıtlara Ait Tadil, Bakım ve Onarım Hizmetleri", 100m),
        ("804", "Yemek Servis Hizmeti", 100m),
        ("805", "Organizasyon Hizmeti", 100m),
        ("806", "İşgücü Temin Hizmetleri", 100m),
        ("807", "Özel Güvenlik Hizmeti", 100m),
        ("808", "Yapı Denetim Hizmetleri", 100m),
        ("809", "Fason Olarak Yaptırılan Tekstil ve Konfeksiyon İşleri, Çanta ve Ayakkabı Dikim İşleri ve Bu İşlere Aracılık Hizmetleri", 100m),
        ("810", "Turistik Mağazalara Verilen Müşteri Bulma/ Götürme Hizmetleri", 100m),
        ("811", "Spor Kulüplerinin Yayın, Reklâm ve İsim Hakkı Gelirlerine Konu İşlemleri", 100m),
        ("812", "Temizlik Hizmeti", 100m),
        ("813", "Çevre ve Bahçe Bakım Hizmetleri", 100m),
        ("814", "Servis Taşımacılığı Hizmeti", 100m),
        ("815", "Her Türlü Baskı ve Basım Hizmetleri", 100m),
        ("816", "Hurda Metalden Elde Edilen Külçe Teslimleri", 100m),
        ("817", "Hurda Metalden Elde Edilenler Dışındaki Bakır, Çinko, Demir Çelik, Alüminyum ve Kurşun Külçe Teslimi", 100m),
        ("818", "Bakır, Çinko, Alüminyum ve Kurşun Ürünlerinin Teslimi", 100m),
        ("819", "İstisnadan Vazgeçenlerin Hurda ve Atık Teslimi", 100m),
        ("820", "Metal, Plastik, Lastik, Kauçuk, Kâğıt ve Cam Hurda ve Atıklardan Elde Edilen Hammadde Teslimi", 100m),
        ("821", "Pamuk, Tiftik, Yün ve Yapağı İle Ham Post ve Deri Teslimleri", 100m),
        ("822", "Ağaç ve Orman Ürünleri Teslimi", 100m),
        ("823", "Yük Taşımacılığı Hizmeti", 100m),
        ("824", "Ticari Reklam Hizmetleri", 100m),
        ("825", "Demir-Çelik Ürünlerinin Teslimi", 100m),
    ];

    public static IEnumerable<WithholdingCode> All() => Codes.Select(c => new WithholdingCode(c.Code, c.Name, c.RatePercent));
}
