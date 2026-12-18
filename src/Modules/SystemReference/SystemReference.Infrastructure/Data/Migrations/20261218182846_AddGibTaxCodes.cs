using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SystemReference.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGibTaxCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vat_exemption_codes",
                schema: "system",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Group = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vat_exemption_codes", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "withholding_codes",
                schema: "system",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    RatePercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_withholding_codes", x => x.Code);
                });

            migrationBuilder.InsertData(
                schema: "system",
                table: "unit_codes",
                columns: new[] { "Code", "Name", "SortOrder" },
                values: new object[,]
                {
                    { "3I", "Kilogram-adet", 360 },
                    { "B32", "Kg-metre kare", 270 },
                    { "CCT", "Ton başına taşıma kapasitesi", 280 },
                    { "CEN", "Yüz adet", 330 },
                    { "CTM", "Karat", 520 },
                    { "D30", "Brüt kalori değeri", 290 },
                    { "D32", "Terawatt saat", 450 },
                    { "D40", "Bin litre", 300 },
                    { "DMK", "Desimetre kare", 500 },
                    { "GFI", "Fisil izotop gramı", 310 },
                    { "GT", "Gross ton", 320 },
                    { "GWH", "Gigawatt saat", 460 },
                    { "KFO", "Difosfor pentaoksit kilogramı", 370 },
                    { "KHY", "Hidrojen peroksit kilogramı", 380 },
                    { "KMA", "Metil aminlerin kilogramı", 390 },
                    { "KNI", "Azotun kilogramı", 400 },
                    { "KPH", "Kilogram potasyum hidroksit", 410 },
                    { "KPO", "Kilogram potasyum oksit", 340 },
                    { "KSD", "%90 kuru ürün kilogramı", 420 },
                    { "KSH", "Sodyum hidroksit kilogramı", 430 },
                    { "KUR", "Uranyum kilogramı", 440 },
                    { "KWT", "Kilowatt", 480 },
                    { "LPA", "Saf alkol litresi", 490 },
                    { "MND", "Kurutulmuş net ağırlıklı kilogramı", 350 },
                    { "MWH", "Megawatt saat (1000 kW.h)", 470 },
                    { "NCL", "Hücre adedi", 510 },
                    { "R9", "Bin metre küp", 540 },
                    { "SM3", "Standart metreküp", 530 },
                    { "T3", "Bin adet", 550 }
                });

            migrationBuilder.InsertData(
                schema: "system",
                table: "vat_exemption_codes",
                columns: new[] { "Code", "Group", "Name", "SortOrder" },
                values: new object[,]
                {
                    { "001", "Konaklama", "Diplomatik İstisna", 950 },
                    { "101", "Otv", "İhracat İstisnası", 860 },
                    { "102", "Otv", "Diplomatik İstisna", 870 },
                    { "103", "Otv", "Askeri Amaçlı İstisna", 880 },
                    { "104", "Otv", "Petrol Arama Faaliyetlerinde Bulunanlara Yapılan Teslimler", 890 },
                    { "105", "Otv", "Uluslararası Anlaşmadan Doğan İstisna", 900 },
                    { "106", "Otv", "Diğer İstisnalar", 910 },
                    { "107", "Otv", "7/a Maddesi Kapsamında Yapılan Teslimler", 920 },
                    { "108", "Otv", "Geçici 5. Madde Kapsamında Yapılan Teslimler", 930 },
                    { "151", "Otv", "ÖTV - İstisna Olmayan Diğer", 940 },
                    { "201", "Kismi", "17/1 Kültür ve Eğitim Amacı Taşıyan İşlemler", 10 },
                    { "202", "Kismi", "17/2-a Sağlık, Çevre Ve Sosyal Yardım Amaçlı İşlemler", 20 },
                    { "204", "Kismi", "17/2-c Yabancı Diplomatik Organ Ve Hayır Kurumlarının Yapacakları Bağışlarla İlgili Mal Ve Hizmet Alışları", 30 },
                    { "205", "Kismi", "17/2-d Taşınmaz Kültür Varlıklarına İlişkin Teslimler ve Mimarlık Hizmetleri", 40 },
                    { "206", "Kismi", "17/2-e Mesleki Kuruluşların İşlemleri", 50 },
                    { "207", "Kismi", "17/3 Askeri Fabrika, Tersane ve Atölyelerin İşlemleri", 60 },
                    { "208", "Kismi", "17/4-c Birleşme, Devir, Dönüşüm ve Bölünme İşlemleri", 70 },
                    { "209", "Kismi", "17/4-e Banka ve Sigorta Muameleleri Vergisi Kapsamına Giren İşlemler", 80 },
                    { "211", "Kismi", "17/4-h Zirai Amaçlı Su Teslimleri İle Köy Tüzel Kişiliklerince Yapılan İçme Suyu teslimleri", 90 },
                    { "212", "Kismi", "17/4-ı Serbest Bölgelerde Verilen Hizmetler", 100 },
                    { "213", "Kismi", "17/4-j Boru Hattı İle Yapılan Petrol Ve Gaz Taşımacılığı", 110 },
                    { "214", "Kismi", "17/4-k Organize Sanayi Bölgelerindeki Arsa ve İşyeri Teslimleri İle Konut Yapı Kooperatiflerinin Üyelerine Konut Teslimleri", 120 },
                    { "215", "Kismi", "17/4-l Varlık Yönetim Şirketlerinin İşlemleri", 130 },
                    { "216", "Kismi", "17/4-m Tasarruf Mevduatı Sigorta Fonunun İşlemleri", 140 },
                    { "217", "Kismi", "17/4-n Basın-Yayın ve Enformasyon Genel Müdürlüğüne Verilen Haber Hizmetleri", 150 },
                    { "218", "Kismi", "KDV 17/4-o md. Gümrük Antrepoları, Geçici Depolama Yerleri ile Gümrüklü Sahalarda Vergisiz Satış Yapılan İşyeri, Depo ve Ardiye Gibi Bağımsız Birimlerin Kiralanması", 160 },
                    { "219", "Kismi", "Hazine , Toplu Konut İdaresi Başkanlığı, Belediyeler, il özel idareleri ve yatırım izleme ve koordinasyon başkanlıklarının İşlemleri", 170 },
                    { "220", "Kismi", "17/4-r İki Tam Yıl Süreyle Sahip Olunan Taşınmaz ve İştirak Hisseleri ile 15/7/2023 tarihinden önce kurumların aktifinde kayıtlı Taşınmaz satışı", 180 },
                    { "221", "Kismi", "Geçici 15 Konut Yapı Kooperatifleri, Belediyeler ve Sosyal Güvenlik Kuruluşlarına Verilen İnşaat Taahhüt Hizmeti", 190 },
                    { "223", "Kismi", "Geçici 20/1 Teknoloji Geliştirme Bölgelerinde Yapılan İşlemler", 200 },
                    { "225", "Kismi", "Geçici 23 Milli Eğitim Bakanlığına Yapılan Bilgisayar Bağışları İle İlgili Teslimler", 210 },
                    { "226", "Kismi", "17/2-b Özel Okulları, Üniversite ve Yüksekokullar Tarafından Verilen Bedelsiz Eğitim Ve Öğretim Hizmetleri", 220 },
                    { "227", "Kismi", "17/2-b Kanunların Gösterdiği Gerek Üzerine Bedelsiz Olarak Yapılan Teslim ve Hizmetler", 230 },
                    { "228", "Kismi", "17/2-b Kanunun (17/1) Maddesinde Sayılan Kurum ve Kuruluşlara Bedelsiz Olarak Yapılan Teslimler", 240 },
                    { "229", "Kismi", "Gıda Bankacılığı Faaliyetinde Bulunan Darülacezeye, Dernek ve Vakıflara Bağışlanan, Gıda, Temizlik, Giyecek ve Yakacak Maddeleri", 250 },
                    { "230", "Kismi", "17/4-g Külçe Altın, Külçe Gümüş Ve Kiymetli Taşlarin Teslimi", 260 },
                    { "231", "Kismi", "17/4-g Metal Plastik, Lastik, Kauçuk, Kağit, Cam Hurda Ve Atıkların Teslimi", 270 },
                    { "232", "Kismi", "17/4-g Döviz, Para, Damga Pulu, Değerli Kağıtlar, Hisse Senedi ve Tahvil Teslimleri", 280 },
                    { "233", "Kismi", "2942 Sayılı Kamulaştırma Kanunu Kapsamında Taşınmazların Kamulaştırmayı Yapan Devlet ve Kamu Tüzel Kişilerine Devri", 290 },
                    { "234", "Kismi", "17/4-ş Konut Finansmanı Amacıyla Teminat Gösterilen ve İpotek Konulan Konutların Teslimi", 300 },
                    { "235", "Kismi", "16/1-c Transit ve Gümrük Antrepo Rejimleri İle Geçici Depolama ve Serbest Bölge Hükümlerinin Uygulandığiı Malların Teslimi", 310 },
                    { "236", "Kismi", "19/2 Usulüne Göre Yürürlüğe Girmiş Uluslararası Anlaşmalar Kapsamındaki İstisnalar (İade Hakkı Tanınmayan)", 320 },
                    { "237", "Kismi", "17/4-t 5300 Sayılı Kanuna Göre Düzenlenen Ürün Senetlerinin İhtisas/Ticaret Borsaları Aracılığıyla İlk Teslimlerinden Sonraki Teslim", 330 },
                    { "238", "Kismi", "17/4-u Varlıkların Varlık Kiralama Şirketlerine Devri İle Bu Varlıkların Varlık Kiralama Şirketlerince Kiralanması ve Devralınan Kuruma Devri", 340 },
                    { "239", "Kismi", "17/4-y Taşınmazların Finansal Kiralama Şirketlerine Devri, Finansal Kiralama Şirketi Tarafından Devredene Kiralanması ve Devri", 350 },
                    { "240", "Kismi", "17/4-z Patentli Veya Faydalı Model Belgeli Buluşa İlişkin Gayri Maddi Hakların Kiralanması, Devri ve Satışı", 360 },
                    { "241", "Kismi", "TürkAkım Gaz Boru Hattı Projesine İlişkin Anlaşmanın (9/b) Maddesinde Yer Alan Hizmetler", 370 },
                    { "242", "Kismi", "KDV 17/4-ö md. Gümrük Antrepoları, Geçici Depolama Yerleri ile Gümrüklü Sahalarda, İthalat ve İhracat İşlemlerine konu mallar ile transit rejim kapsamında işlem gören mallar için verilen ardiye, depolama ve terminal hizmetleri", 380 },
                    { "250", "Kismi", "Diğerleri", 390 },
                    { "301", "Tam", "11/1-a Mal İhracatı", 400 },
                    { "302", "Tam", "11/1-a Hizmet İhracatı", 410 },
                    { "303", "Tam", "11/1-a Roaming Hizmetleri", 420 },
                    { "304", "Tam", "13/a Deniz Hava ve Demiryolu Taşıma Araçlarının Teslimi İle İnşa, Tadil, Bakım ve Onarımları", 430 },
                    { "305", "Tam", "13/b Deniz ve Hava Taşıma Araçları İçin Liman Ve Hava Meydanlarında Yapılan Hizmetler", 440 },
                    { "306", "Tam", "13/c Petrol Aramaları ve Petrol Boru Hatlarının İnşa ve Modernizasyonuna İlişkin Yapılan Teslim ve Hizmetler", 450 },
                    { "307", "Tam", "13/c Maden Arama, Altın, Gümüş ve Platin Madenleri İçin İşletme, Zenginleştirme Ve Rafinaj Faaliyetlerine İlişkin Teslim Ve Hizmetler", 460 },
                    { "308", "Tam", "13/d Teşvikli Yatırım Mallarının Teslimi", 470 },
                    { "309", "Tam", "13/e Liman Ve Hava Meydanlarının İnşası, Yenilenmesi Ve Genişletilmesi", 480 },
                    { "310", "Tam", "13/f Ulusal Güvenlik Amaçlı Teslim ve Hizmetler", 490 },
                    { "311", "Tam", "14/1 Uluslararası Taşımacılık", 500 },
                    { "312", "Tam", "15/a Diplomatik Organ Ve Misyonlara Yapılan Teslim ve Hizmetler", 510 },
                    { "313", "Tam", "15/b Uluslararası Kuruluşlara Yapılan Teslim ve Hizmetler", 520 },
                    { "314", "Tam", "19/2 Usulüne Göre Yürürlüğe Girmiş Uluslar Arası Anlaşmalar Kapsamındaki İstisnalar", 530 },
                    { "315", "Tam", "14/3 İhraç Konusu Eşyayı Taşıyan Kamyon, Çekici ve Yarı Romorklara Yapılan Motorin Teslimleri", 540 },
                    { "316", "Tam", "11/1-a Serbest Bölgelerdeki Müşteriler İçin Yapılan Fason Hizmetler", 550 },
                    { "317", "Tam", "17/4-s Engellilerin Eğitimleri, Meslekleri ve Günlük Yaşamlarına İlişkin Araç-Gereç ve Bilgisayar Programları", 560 },
                    { "318", "Tam", "Geçici 29 3996 Sayılı Kanuna Göre Yap-İşlet-Devret Modeli Çerçevesinde Gerçekleştirilecek Projeler, 3359 Sayılı Kanuna Göre Kiralama Karşılığı Yaptırılan Sağlık Tesislerine İlişkin Projeler ve 652 Sayılı Kanun Hükmünde Kararnameye Göre Kiralama Karşılığı Yaptırılan Eğitim Öğretim Tesislerine İlişkin Projelere İlişkin Teslim ve Hizmetler", 570 },
                    { "319", "Tam", "13/g Başbakanlık Merkez Teşkilatına Yapılan Araç Teslimleri", 580 },
                    { "320", "Tam", "Geçici 16 (6111 sayılı K.) İSMEP Kapsamında İstanbul İl Özel İdaresi'ne Bağlı Olarak Faaliyet Gösteren \"İstanbul Proje Koordinasyon Birimi\"ne Yapılacak Teslim ve Hizmetler", 590 },
                    { "321", "Tam", "Geçici 26 Birleşmiş Milletler (BM) ile Kuzey Atlantik Antlaşması Teşkilatı (NATO) Temsilcilikleri ve Bu Teşkilatlara Bağlı Program, Fon ve Özel İhtisas Kuruluşları ile İktisadi İşbirliği ve Kalkınma Teşkilatına (OECD) Resmi Kullanımları İçin Yapılacak Mal Teslimi ve Hizmet İfaları, Bunların Sosyal ve Ekonomik Yardım Amacıyla Bedelsiz Olarak Yapacakları Mal Teslimi ve Hizmet İfaları İle İlgili Bunlara Yapılan Mal Teslimi ve Hizmet İfaları", 600 },
                    { "322", "Tam", "11/1-a Türkiye'de İkamet Etmeyenlere Özel Fatura ile Yapılan Teslimler (Bavul Ticareti)", 610 },
                    { "323", "Tam", "13/ğ 5300 Sayılı Kanuna Göre Düzenlenen Ürün Senetlerinin İhtisas/Ticaret Borsaları Aracılığıyla İlk Teslimi", 620 },
                    { "324", "Tam", "13/h Türkiye Kızılay Derneğine Yapılan Teslim ve Hizmetler ile Türkiye Kızılay Derneğinin Teslim ve Hizmetleri", 630 },
                    { "325", "Tam", "13/ı Yem Teslimleri", 640 },
                    { "326", "Tam", "13/ı Gıda, Tarım ve Hayvancılık Bakanlığı Tarafından Tescil Edilmiş Gübrelerin Teslimi", 650 },
                    { "327", "Tam", "13/ı Gıda, Tarım ve Hayvancılık Bakanlığı Tarafından Tescil Edilmiş Gübrelerin İçeriğinde Bulunan Hammaddelerin Gübre Üreticilerine Teslimi", 660 },
                    { "328", "Tam", "13/i Konut veya İşyeri Teslimleri", 670 },
                    { "329", "Tam", "Eğitimde Fırsatları Artırma ve Teknolojiyi İyileştirme Hareketi (FATİH) projesi Kapsamında Milli Eğitim Bakanlığına Yapılacak Mal Teslimi ve Hizmet İfası", 680 },
                    { "330", "Tam", "KDV 13/j md. Organize Sanayi Bölgeleri ile Küçük Sanayi Sitelerinin İnşasına İlişkin Teslim ve Hizmetler", 690 },
                    { "331", "Tam", "KDV 13/m md. Ar-Ge, Yenilik ve Tasarım Faaliyetlerinde Kullanılmak Üzere Yapılan Yeni Makina ve Teçhizat Teslimlerinde İstisna", 700 },
                    { "332", "Tam", "KDV Geçici 39. Md. İmalat Sanayiinde Kullanılmak Üzere Yapılan Yeni Makina ve Teçhizat Teslimlerinde İstisna", 710 },
                    { "333", "Tam", "KDV 13/k md. Kapsamında Genel ve Özel Bütçeli Kamu İdarelerine, İl Özel İdarelerine, Belediyelere ve Köylere bağışlanan Tesislerin İnşasına İlişkin İstisna", 720 },
                    { "334", "Tam", "KDV 13/l md. Kapsamında Yabancılara Verilen Sağlık Hizmetlerinde İstisna", 730 },
                    { "335", "Tam", "KDV 13/n Basılı Kitap ve Süreli Yayınların Teslimleri", 740 },
                    { "336", "Tam", "Geçici 46 UEFA Müsabakaları Kapsamında Yapılacak Teslim ve Hizmetler", 750 },
                    { "337", "Tam", "Türk Akım Gaz Boru Hattı Projesine İlişkin Anlaşmanın (9/h) Maddesi Kapsamındaki Gaz Taşıma Hizmetleri", 760 },
                    { "338", "Tam", "İmalatçıların Mal İhracatları", 770 },
                    { "339", "Tam", "İmalat Sanayii ile Turizme Yönelik Yatırım Teşvik Belgesi Kapsamındaki İnşaat İşlerine İlişkin Teslim ve Hizmetler", 780 },
                    { "340", "Tam", "Elektrik Motorlu Taşıt Araçlarının Geliştirilmesine Yönelik Mühendislik Hizmetleri", 790 },
                    { "341", "Tam", "Afetzedelere Bağışlanacak Konutların İnşasına İlişkin İstisna", 800 },
                    { "342", "Tam", "Genel Bütçeli Kamu İdarelerine Bağışlanacak Taşınmazların İnşasına İlişkin İstisna", 810 },
                    { "343", "Tam", "Genel Bütçeli Kamu İdarelerine Bağışlanacak Konutların Yabancı Devlet Kurum ve Kuruluşlarına Teslimine İlişkin İstisna", 820 },
                    { "344", "Tam", "13/o Milli Savunma ve İç Güvenlik İhtiyaçlarında Kullanılmak Üzere Taşıt Teslimi", 830 },
                    { "350", "Tam", "Diğerleri", 840 },
                    { "351", "Tam", "KDV - İstisna Olmayan Diğer", 850 },
                    { "555", "Diger", "KDV Oran Kontrolüne Tabi Olmayan Satışlar", 1120 },
                    { "701", "IhracKayitli", "3065 s. KDV Kanununun 11/1-c md. Kapsamındaki İhraç Kayıtlı Satış", 1080 },
                    { "702", "IhracKayitli", "DİİB ve Geçici Kabul Rejimi Kapsamındaki Satışlar", 1090 },
                    { "703", "IhracKayitli", "4760 s. ÖTV Kanununun 8/2 Md. Kapsamındaki İhraç Kayıtlı Satış", 1100 },
                    { "704", "IhracKayitli", "3065 sayılı KDV Kanununun (11/1-c) maddesi ve 4760 s. Ötv Kanununun 8/2. Md. Kapsamındaki İhraç Kayıtlı Satış", 1110 },
                    { "801", "OzelMatrah", "Milli Piyango, Spor Toto vb. Oyunlar", 960 },
                    { "802", "OzelMatrah", "At Yarışları ve Diğer Müşterek Bahis ve Talih Oyunları", 970 },
                    { "803", "OzelMatrah", "Profesyonel Sanatçıların Yer Aldığı Gösteriler, Konserler, Profesyonel Sporcuların Katıldığı Sportif Faaliyetler, Maçlar, Yarışlar ve Yarışmalar", 980 },
                    { "804", "OzelMatrah", "Gümrük Depolarında ve Müzayede Mahallerinde Yapılan Satışlar", 990 },
                    { "805", "OzelMatrah", "Altından Mamül veya Altın İçeren Ziynet Eşyaları İle Sikke Altınların Teslimi", 1000 },
                    { "806", "OzelMatrah", "Tütün Mamülleri", 1010 },
                    { "807", "OzelMatrah", "Muzır Neşriyat Kapsamındaki Gazete, Dergi vb. Periyodik Yayınlar", 1020 },
                    { "808", "OzelMatrah", "Gümüşten Mamul veya Gümüş İçeren Ziynet Eşyaları ile Sikke Gümüşlerin Teslimi", 1030 },
                    { "809", "OzelMatrah", "Belediyeler Tarafından Yapılan Şehir İçi Yolcu Taşımacılığında Kullanılan Biletlerin ve Kartların Bayiler Tarafından Satışı", 1040 },
                    { "810", "OzelMatrah", "Ön Ödemeli Elektronik Haberleşme Hizmetleri", 1050 },
                    { "811", "OzelMatrah", "TŞOF Tarafından Araç Plakaları ile Sürücü Kurslarında Kullanılan Bir Kısım Evrakın Teslimi", 1060 },
                    { "812", "OzelMatrah", "KDV Uygulanmadan Alınan İkinci El Motorlu Kara Taşıtı veya Taşınmaz Teslimi", 1070 }
                });

            migrationBuilder.InsertData(
                schema: "system",
                table: "withholding_codes",
                columns: new[] { "Code", "Name", "RatePercent" },
                values: new object[,]
                {
                    { "601", "Yapım İşleri ile Bu İşlerle Birlikte İfa Edilen Mühendislik-Mimarlık ve Etüt-Proje Hizmetleri", 40m },
                    { "602", "Etüt, Plan-Proje, Danışmanlık, Denetim ve Benzeri Hizmetler", 90m },
                    { "603", "Makine, Teçhizat, Demirbaş ve Taşıtlara Ait Tadil, Bakım ve Onarım Hizmetleri", 70m },
                    { "604", "Yemek Servis Hizmeti", 50m },
                    { "605", "Organizasyon Hizmeti", 50m },
                    { "606", "İşgücü Temin Hizmetleri", 90m },
                    { "607", "Özel Güvenlik Hizmeti", 90m },
                    { "608", "Yapı Denetim Hizmetleri", 90m },
                    { "609", "Fason Olarak Yaptırılan Tekstil ve Konfeksiyon İşleri, Çanta ve Ayakkabı Dikim İşleri ve Bu İşlere Aracılık Hizmetleri", 70m },
                    { "610", "Turistik Mağazalara Verilen Müşteri Bulma/ Götürme Hizmetleri", 90m },
                    { "611", "Spor Kulüplerinin Yayın, Reklâm ve İsim Hakkı Gelirlerine Konu İşlemleri", 90m },
                    { "612", "Temizlik Hizmeti", 90m },
                    { "613", "Çevre ve Bahçe Bakım Hizmetleri", 90m },
                    { "614", "Servis Taşımacılığı Hizmeti", 50m },
                    { "615", "Her Türlü Baskı ve Basım Hizmetleri", 70m },
                    { "616", "Diğer Hizmetler", 50m },
                    { "617", "Hurda Metalden Elde Edilen Külçe Teslimleri", 70m },
                    { "618", "Hurda Metalden Elde Edilenler Dışındaki Bakır, Çinko, Demir Çelik, Alüminyum ve Kurşun Külçe Teslimi", 70m },
                    { "619", "Bakır, Çinko, Alüminyum ve Kurşun Ürünlerinin Teslimi", 70m },
                    { "620", "İstisnadan Vazgeçenlerin Hurda ve Atık Teslimi", 70m },
                    { "621", "Metal, Plastik, Lastik, Kauçuk, Kâğıt ve Cam Hurda ve Atıklardan Elde Edilen Hammadde Teslimi", 90m },
                    { "622", "Pamuk, Tiftik, Yün ve Yapağı İle Ham Post ve Deri Teslimleri", 90m },
                    { "623", "Ağaç ve Orman Ürünleri Teslimi", 50m },
                    { "624", "Yük Taşımacılığı Hizmeti", 20m },
                    { "625", "Ticari Reklam Hizmetleri", 30m },
                    { "626", "Diğer Teslimler", 20m },
                    { "627", "Demir-Çelik Ürünlerinin Teslimi", 50m },
                    { "801", "Yapım İşleri ile Bu İşlerle Birlikte İfa Edilen Mühendislik-Mimarlık ve Etüt-Proje Hizmetleri", 100m },
                    { "802", "Etüt, Plan-Proje, Danışmanlık, Denetim ve Benzeri Hizmetler", 100m },
                    { "803", "Makine, Teçhizat, Demirbaş ve Taşıtlara Ait Tadil, Bakım ve Onarım Hizmetleri", 100m },
                    { "804", "Yemek Servis Hizmeti", 100m },
                    { "805", "Organizasyon Hizmeti", 100m },
                    { "806", "İşgücü Temin Hizmetleri", 100m },
                    { "807", "Özel Güvenlik Hizmeti", 100m },
                    { "808", "Yapı Denetim Hizmetleri", 100m },
                    { "809", "Fason Olarak Yaptırılan Tekstil ve Konfeksiyon İşleri, Çanta ve Ayakkabı Dikim İşleri ve Bu İşlere Aracılık Hizmetleri", 100m },
                    { "810", "Turistik Mağazalara Verilen Müşteri Bulma/ Götürme Hizmetleri", 100m },
                    { "811", "Spor Kulüplerinin Yayın, Reklâm ve İsim Hakkı Gelirlerine Konu İşlemleri", 100m },
                    { "812", "Temizlik Hizmeti", 100m },
                    { "813", "Çevre ve Bahçe Bakım Hizmetleri", 100m },
                    { "814", "Servis Taşımacılığı Hizmeti", 100m },
                    { "815", "Her Türlü Baskı ve Basım Hizmetleri", 100m },
                    { "816", "Hurda Metalden Elde Edilen Külçe Teslimleri", 100m },
                    { "817", "Hurda Metalden Elde Edilenler Dışındaki Bakır, Çinko, Demir Çelik, Alüminyum ve Kurşun Külçe Teslimi", 100m },
                    { "818", "Bakır, Çinko, Alüminyum ve Kurşun Ürünlerinin Teslimi", 100m },
                    { "819", "İstisnadan Vazgeçenlerin Hurda ve Atık Teslimi", 100m },
                    { "820", "Metal, Plastik, Lastik, Kauçuk, Kâğıt ve Cam Hurda ve Atıklardan Elde Edilen Hammadde Teslimi", 100m },
                    { "821", "Pamuk, Tiftik, Yün ve Yapağı İle Ham Post ve Deri Teslimleri", 100m },
                    { "822", "Ağaç ve Orman Ürünleri Teslimi", 100m },
                    { "823", "Yük Taşımacılığı Hizmeti", 100m },
                    { "824", "Ticari Reklam Hizmetleri", 100m },
                    { "825", "Demir-Çelik Ürünlerinin Teslimi", 100m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vat_exemption_codes",
                schema: "system");

            migrationBuilder.DropTable(
                name: "withholding_codes",
                schema: "system");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "3I");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "B32");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "CCT");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "CEN");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "CTM");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "D30");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "D32");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "D40");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "DMK");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "GFI");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "GT");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "GWH");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KFO");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KHY");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KMA");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KNI");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KPH");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KPO");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KSD");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KSH");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KUR");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "KWT");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "LPA");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "MND");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "MWH");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "NCL");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "R9");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "SM3");

            migrationBuilder.DeleteData(
                schema: "system",
                table: "unit_codes",
                keyColumn: "Code",
                keyValue: "T3");
        }
    }
}
